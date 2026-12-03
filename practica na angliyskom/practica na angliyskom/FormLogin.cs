using System;
using System.Data.OleDb;
using System.IO;
using System.Windows.Forms;

namespace practica_na_angliyskom
{
    public partial class FormLogin : Form
    {
        public FormLogin()
        {
            InitializeComponent();
        }

        private string GetConnectionString()
        {
            string projectFolder = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\.."));
            string dbPath = Path.Combine(projectFolder, "Microsoft Access Database.accdb");
            return $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};";
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string fio = System.Text.RegularExpressions.Regex.Replace(txtFio.Text.Trim(), @"\s+", " ");
            string phone = txtPhone.Text.Trim();

            if (string.IsNullOrEmpty(fio) || string.IsNullOrEmpty(phone))
            {
                MessageBox.Show("Введите ФИО и номер телефона!");
                return;
            }

            if (string.Equals(fio, "admin", StringComparison.OrdinalIgnoreCase) && phone == "admin")
            {
                MessageBox.Show("Вы вошли как Администратор!");
                this.Hide();
                Form1 adminForm = new Form1(0, "Администратор", true);
                adminForm.FormClosed += (s, args) => this.Close();
                adminForm.Show();
                return;
            }

            try
            {
                using (OleDbConnection conn = new OleDbConnection(GetConnectionString()))
                {
                    conn.Open();
                    string query = "SELECT [КодКлиента], [ФИО], [Телефон] FROM [Клиенты]";

                    using (OleDbCommand cmd = new OleDbCommand(query, conn))
                    using (OleDbDataReader reader = cmd.ExecuteReader())
                    {
                        bool found = false;
                        int clientId = 0;
                        string realFio = fio;

                        while (reader.Read())
                        {
                            string dbFio = System.Text.RegularExpressions.Regex.Replace(reader["ФИО"].ToString().Trim(), @"\s+", " ");
                            string dbPhone = reader["Телефон"].ToString().Trim();

                            if (string.Equals(dbFio, fio, StringComparison.OrdinalIgnoreCase) && dbPhone == phone)
                            {
                                found = true;
                                clientId = Convert.ToInt32(reader["КодКлиента"]);
                                realFio = dbFio;
                                break;
                            }
                        }

                        if (found)
                        {
                            MessageBox.Show($"Добро пожаловать, {realFio}!");
                            this.Hide();
                            Form1 mainForm = new Form1(clientId, realFio, false);
                            mainForm.FormClosed += (s, args) => this.Close();
                            mainForm.Show();
                        }
                        else
                        {
                            MessageBox.Show("Пользователь не найден! Проверьте данные или зарегистрируйтесь.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при входе:\n" + ex.Message);
            }
        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            Form2 regForm = new Form2();
            regForm.ShowDialog();
        }
    }
}
