using System;
using System.Data.OleDb;
using System.Windows.Forms;
using System.Configuration;


namespace practica_na_angliyskom
{
    public partial class Form2 : Form
    {
        public Form2()
        {
            InitializeComponent();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string fio = txtFio.Text.Trim();
            string phone = txtPhone.Text.Trim();

            if (string.IsNullOrEmpty(fio) || string.IsNullOrEmpty(phone))
            {
                MessageBox.Show("Заполни оба поля!");
                return;
            }

            string projectFolder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\.."));
            string dbPath = System.IO.Path.Combine(projectFolder, "Microsoft Access Database.accdb");
            string connString = $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};";

            try
            {
                int newClientId = 0;

                using (OleDbConnection conn = new OleDbConnection(connString))
                {
                    conn.Open();
                    string query = "INSERT INTO [Клиенты] ([ФИО], [Телефон]) VALUES (?, ?)";

                    using (OleDbCommand cmd = new OleDbCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("?", fio);
                        cmd.Parameters.AddWithValue("?", phone);
                        cmd.ExecuteNonQuery();
                    }

                    // Получаем ID только что зарегистрированного клиента
                    using (OleDbCommand cmdId = new OleDbCommand("SELECT @@IDENTITY", conn))
                    {
                        newClientId = Convert.ToInt32(cmdId.ExecuteScalar());
                    }
                }

                MessageBox.Show("Регистрация прошла успешно! Переходим к выбору билета.");
                this.Hide();

                FormBuy buyForm = new FormBuy(newClientId, fio);
                buyForm.ShowDialog();

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка:\n" + ex.Message);
            }
        }

    }
} 
        
    
