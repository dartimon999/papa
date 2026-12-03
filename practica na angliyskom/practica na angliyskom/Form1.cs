using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace practica_na_angliyskom
{
    public partial class Form1 : Form
    {
        private int _clientId;
        private string _clientFio;
        private bool _isAdmin;
        private DataGridView dgvMyTickets;

        public Form1(int clientId = 0, string clientFio = "Гость", bool isAdmin = false)
        {
            InitializeComponent();
            _clientId = clientId;
            _clientFio = clientFio;
            _isAdmin = isAdmin;
        }

        private string GetRootConnectionString()
        {
            string projectFolder = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\.."));
            string dbPath = Path.Combine(projectFolder, "Microsoft Access Database.accdb");
            return $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};";
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            string rootConn = GetRootConnectionString();
            this.фильмыTableAdapter.Connection.ConnectionString = rootConn;
            this.сеансыTableAdapter.Connection.ConnectionString = rootConn;
            this.клиентыTableAdapter.Connection.ConnectionString = rootConn;
            this.кинотеатрыTableAdapter.Connection.ConnectionString = rootConn;
            this.залыTableAdapter.Connection.ConnectionString = rootConn;
            this.заказыTableAdapter.Connection.ConnectionString = rootConn;
            this.билетыTableAdapter.Connection.ConnectionString = rootConn;

            if (_isAdmin)
            {
                this.Text = "Панель Администратора";
                this.фильмыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Фильмы);
                this.кинотеатрыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Кинотеатры);
                this.сеансыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Сеансы);
                this.клиентыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Клиенты);
                this.залыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Залы);
                this.заказыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Заказы);
                this.билетыTableAdapter.Fill(this.microsoft_Access_DatabaseDataSet.Билеты);

                удалитьЗаписьToolStripMenuItem.Visible = true;
                купитьБилетToolStripMenuItem.Visible = false;

                DataGridView[] grids = { dataGridView1, dataGridView2, dataGridView3, dataGridView4, dataGridView5, dataGridView6, dataGridView7 };
                foreach (DataGridView dgv in grids)
                {
                    dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                    dgv.MultiSelect = false;
                }

                клиентыToolStripMenuItem_Click(sender, e);
            }
            else
            {
                this.Text = "Мои билеты — " + _clientFio;
                удалитьЗаписьToolStripMenuItem.Visible = false;
                таблицыToolStripMenuItem.Visible = false;

                dataGridView1.Visible = false;
                dataGridView2.Visible = false;
                dataGridView3.Visible = false;
                dataGridView4.Visible = false;
                dataGridView5.Visible = false;
                dataGridView6.Visible = false;
                dataGridView7.Visible = false;

                dgvMyTickets = new DataGridView();
                dgvMyTickets.Location = dataGridView1.Location;
                dgvMyTickets.Size = dataGridView1.Size;
                dgvMyTickets.Anchor = dataGridView1.Anchor;
                dgvMyTickets.ReadOnly = true;
                dgvMyTickets.AllowUserToAddRows = false;
                dgvMyTickets.AllowUserToDeleteRows = false;
                dgvMyTickets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dgvMyTickets.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                this.Controls.Add(dgvMyTickets);
                dgvMyTickets.BringToFront();

                LoadClientTickets();
            }
        }

        private void LoadClientTickets()
        {
            if (dgvMyTickets == null) return;

            try
            {
                using (OleDbConnection conn = new OleDbConnection(GetRootConnectionString()))
                {
                    conn.Open();

                    DataTable dtOrders = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Заказы]", conn).Fill(dtOrders);

                    DataTable dtTickets = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Билеты]", conn).Fill(dtTickets);

                    DataTable dtSessions = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Сеансы]", conn).Fill(dtSessions);

                    DataTable dtFilms = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Фильмы]", conn).Fill(dtFilms);

                    DataTable dtHalls = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Залы]", conn).Fill(dtHalls);

                    DataTable dtCinemas = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Кинотеатры]", conn).Fill(dtCinemas);

                    Dictionary<int, string> filmsMap = new Dictionary<int, string>();
                    foreach (DataRow r in dtFilms.Rows)
                        filmsMap[Convert.ToInt32(r[0])] = r[1].ToString();

                    Dictionary<int, string> cinemasMap = new Dictionary<int, string>();
                    foreach (DataRow r in dtCinemas.Rows)
                        cinemasMap[Convert.ToInt32(r[0])] = r[1].ToString();

                    Dictionary<int, DataRow> hallsMap = new Dictionary<int, DataRow>();
                    foreach (DataRow r in dtHalls.Rows)
                        hallsMap[Convert.ToInt32(r[0])] = r;

                    Dictionary<int, DataRow> sessionsMap = new Dictionary<int, DataRow>();
                    foreach (DataRow r in dtSessions.Rows)
                        sessionsMap[Convert.ToInt32(r[0])] = r;

                    HashSet<int> myOrderIds = new HashSet<int>();
                    foreach (DataRow r in dtOrders.Rows)
                    {
                        if (Convert.ToInt32(r[1]) == _clientId)
                            myOrderIds.Add(Convert.ToInt32(r[0]));
                    }

                    int dateColIdx = -1;
                    int priceColIdx = -1;
                    for (int i = 0; i < dtSessions.Columns.Count; i++)
                    {
                        Type t = dtSessions.Columns[i].DataType;
                        if (t == typeof(DateTime)) dateColIdx = i;
                        else if (t == typeof(decimal) || t == typeof(double) || t == typeof(float)) priceColIdx = i;
                    }

                    DataTable result = new DataTable();
                    result.Columns.Add("Фильм", typeof(string));
                    result.Columns.Add("Кинотеатр", typeof(string));
                    result.Columns.Add("Зал", typeof(string));
                    result.Columns.Add("Сеанс", typeof(string));
                    result.Columns.Add("Место", typeof(string));
                    result.Columns.Add("Цена (руб.)", typeof(string));

                    foreach (DataRow tRow in dtTickets.Rows)
                    {
                        int orderId = Convert.ToInt32(tRow[1]);
                        if (!myOrderIds.Contains(orderId)) continue;

                        int sessionId = Convert.ToInt32(tRow[2]);
                        string seatText = dtTickets.Columns.Count > 3 ? tRow[3].ToString() : "—";

                        string filmName = "—";
                        string cinemaName = "—";
                        string hallNum = "—";
                        string sessionDate = "Сеанс №" + sessionId;
                        string priceText = "—";

                        if (sessionsMap.ContainsKey(sessionId))
                        {
                            DataRow sRow = sessionsMap[sessionId];
                            int filmId = Convert.ToInt32(sRow[1]);
                            int hallId = Convert.ToInt32(sRow[2]);

                            if (filmsMap.ContainsKey(filmId))
                                filmName = filmsMap[filmId];

                            if (hallsMap.ContainsKey(hallId))
                            {
                                DataRow hRow = hallsMap[hallId];
                                hallNum = "Зал №" + hRow[2].ToString();
                                int cinemaId = Convert.ToInt32(hRow[1]);
                                if (cinemasMap.ContainsKey(cinemaId))
                                    cinemaName = cinemasMap[cinemaId];
                            }

                            if (dateColIdx >= 0)
                                sessionDate = Convert.ToDateTime(sRow[dateColIdx]).ToString("dd.MM.yyyy HH:mm");

                            if (priceColIdx >= 0)
                                priceText = Convert.ToDecimal(sRow[priceColIdx]).ToString("0.##");
                        }

                        result.Rows.Add(filmName, cinemaName, hallNum, sessionDate, seatText, priceText);
                    }

                    dgvMyTickets.DataSource = result;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки ваших билетов:\n" + ex.Message);
            }
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView7_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void билетыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void заказыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView3_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void залыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView4_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void кинотеатрыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView5_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void клиентыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView6_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void сеансыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void фильмыBindingSource_CurrentChanged(object sender, EventArgs e)
        {

        }

        private void выходToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void билетыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = true;
            dataGridView2.Visible = false;
            dataGridView3.Visible = false;
            dataGridView4.Visible = false;
            dataGridView5.Visible = false;
            dataGridView6.Visible = false;
            dataGridView7.Visible = false;
        }

        private void заказыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = false;
            dataGridView2.Visible = true;
            dataGridView3.Visible = false;
            dataGridView4.Visible = false;
            dataGridView5.Visible = false;
            dataGridView6.Visible = false;
            dataGridView7.Visible = false;
        }

        private void залыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = false;
            dataGridView2.Visible = false;
            dataGridView3.Visible = true;
            dataGridView4.Visible = false;
            dataGridView5.Visible = false;
            dataGridView6.Visible = false;
            dataGridView7.Visible = false;
        }

        private void кинотеатрыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = false;
            dataGridView2.Visible = false;
            dataGridView3.Visible = false;
            dataGridView4.Visible = true;
            dataGridView5.Visible = false;
            dataGridView6.Visible = false;
            dataGridView7.Visible = false;
        }

        private void клиентыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = false;
            dataGridView2.Visible = false;
            dataGridView3.Visible = false;
            dataGridView4.Visible = false;
            dataGridView5.Visible = true;
            dataGridView6.Visible = false;
            dataGridView7.Visible = false;
        }

        private void сеансыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = false;
            dataGridView2.Visible = false;
            dataGridView3.Visible = false;
            dataGridView4.Visible = false;
            dataGridView5.Visible = false;
            dataGridView6.Visible = true;
            dataGridView7.Visible = false;
        }

        private void фильмыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = false;
            dataGridView2.Visible = false;
            dataGridView3.Visible = false;
            dataGridView4.Visible = false;
            dataGridView5.Visible = false;
            dataGridView6.Visible = false;
            dataGridView7.Visible = true;
        }

        private void купитьБилетToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FormBuy buyForm = new FormBuy(_clientId, _clientFio);
            buyForm.ShowDialog();
            if (!_isAdmin)
            {
                LoadClientTickets();
            }
        }

        private void удалитьЗаписьToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!_isAdmin) return;

            DataGridView activeGrid = null;
            string tableName = "";
            string idColumnName = "";

            if (dataGridView1.Visible) { activeGrid = dataGridView1; tableName = "Билеты"; idColumnName = "КодБилета"; }
            else if (dataGridView2.Visible) { activeGrid = dataGridView2; tableName = "Заказы"; idColumnName = "КодЗаказа"; }
            else if (dataGridView3.Visible) { activeGrid = dataGridView3; tableName = "Залы"; idColumnName = "КодЗала"; }
            else if (dataGridView4.Visible) { activeGrid = dataGridView4; tableName = "Кинотеатры"; idColumnName = "КодКинотеатра"; }
            else if (dataGridView5.Visible) { activeGrid = dataGridView5; tableName = "Клиенты"; idColumnName = "КодКлиента"; }
            else if (dataGridView6.Visible) { activeGrid = dataGridView6; tableName = "Сеансы"; idColumnName = "КодСеанса"; }
            else if (dataGridView7.Visible) { activeGrid = dataGridView7; tableName = "Фильмы"; idColumnName = "КодФильма"; }

            if (activeGrid == null || activeGrid.CurrentRow == null || activeGrid.CurrentRow.IsNewRow)
            {
                MessageBox.Show("Сначала выберите строку в таблице для удаления!");
                return;
            }

            object idVal = activeGrid.CurrentRow.Cells[0].Value;
            if (idVal == null || idVal == DBNull.Value)
            {
                MessageBox.Show("Не удалось определить код записи.");
                return;
            }

            int recordId = Convert.ToInt32(idVal);

            DialogResult confirm = MessageBox.Show(
                $"Удалить запись с кодом {recordId} из таблицы «{tableName}»?",
                "Подтверждение удаления",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                using (OleDbConnection conn = new OleDbConnection(GetRootConnectionString()))
                {
                    conn.Open();
                    string sql = $"DELETE FROM [{tableName}] WHERE [{idColumnName}] = ?";
                    using (OleDbCommand cmd = new OleDbCommand(sql, conn))
                    {
                        cmd.Parameters.Add("?", OleDbType.Integer).Value = recordId;
                        cmd.ExecuteNonQuery();
                    }
                }

                activeGrid.Rows.Remove(activeGrid.CurrentRow);
                MessageBox.Show("Запись успешно удалена из базы!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось удалить запись (возможно, на неё ссылаются другие таблицы, например сначала удалите билеты и заказы клиента):\n\n" + ex.Message);
            }
        }
    }
}
