using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Windows.Forms;

namespace practica_na_angliyskom
{
    public partial class FormBuy : Form
    {
        private int _clientId;
        private string _clientFio;
        private decimal _currentPrice = 0;

        private DataTable _dtSessions;
        private DataTable _dtHalls;

        public FormBuy(int clientId, string clientFio)
        {
            InitializeComponent();
            _clientId = clientId;
            _clientFio = clientFio;
        }

        private string GetConnectionString()
        {
            string projectFolder = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\.."));
            string dbPath = Path.Combine(projectFolder, "Microsoft Access Database.accdb");
            return $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};";
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.Text = "Покупка билета — " + _clientFio;

            LoadAllData();

            cmbFilm.SelectedIndexChanged += (s, ev) => FilterSessions();
            cmbCinema.SelectedIndexChanged += (s, ev) => FilterSessions();
            cmbSession.SelectedIndexChanged += (s, ev) => UpdatePrice();

            FilterSessions();
        }

        private void LoadAllData()
        {
            try
            {
                using (OleDbConnection conn = new OleDbConnection(GetConnectionString()))
                {
                    conn.Open();

                    DataTable dtFilms = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Фильмы]", conn).Fill(dtFilms);
                    cmbFilm.DisplayMember = dtFilms.Columns[1].ColumnName;
                    cmbFilm.ValueMember = dtFilms.Columns[0].ColumnName;
                    cmbFilm.DataSource = dtFilms;

                    DataTable dtCinemas = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Кинотеатры]", conn).Fill(dtCinemas);
                    cmbCinema.DisplayMember = dtCinemas.Columns[1].ColumnName;
                    cmbCinema.ValueMember = dtCinemas.Columns[0].ColumnName;
                    cmbCinema.DataSource = dtCinemas;

                    _dtHalls = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Залы]", conn).Fill(_dtHalls);

                    _dtSessions = new DataTable();
                    new OleDbDataAdapter("SELECT * FROM [Сеансы]", conn).Fill(_dtSessions);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных:\n" + ex.Message);
            }
        }

        private void FilterSessions()
        {
            if (_dtSessions == null || _dtHalls == null || cmbFilm.SelectedValue == null || cmbCinema.SelectedValue == null)
                return;

            int filmId;
            int cinemaId;
            if (!int.TryParse(cmbFilm.SelectedValue.ToString(), out filmId) ||
                !int.TryParse(cmbCinema.SelectedValue.ToString(), out cinemaId))
                return;

            // Автоматически определяем индексы столбцов в таблице Сеансы по их типу данных
            int dateColIdx = -1;
            int priceColIdx = -1;
            for (int i = 0; i < _dtSessions.Columns.Count; i++)
            {
                Type colType = _dtSessions.Columns[i].DataType;
                if (colType == typeof(DateTime))
                    dateColIdx = i;
                else if (colType == typeof(decimal) || colType == typeof(double) || colType == typeof(float))
                    priceColIdx = i;
            }

            DataTable dtFiltered = new DataTable();
            dtFiltered.Columns.Add("SessionId", typeof(int));
            dtFiltered.Columns.Add("DisplayInfo", typeof(string));
            dtFiltered.Columns.Add("Price", typeof(decimal));

            foreach (DataRow sRow in _dtSessions.Rows)
            {
                int sFilmId = Convert.ToInt32(sRow[1]);
                if (sFilmId != filmId)
                    continue;

                int sHallId = Convert.ToInt32(sRow[2]);

                foreach (DataRow hRow in _dtHalls.Rows)
                {
                    if (Convert.ToInt32(hRow[0]) == sHallId && Convert.ToInt32(hRow[1]) == cinemaId)
                    {
                        int sessionId = Convert.ToInt32(sRow[0]);
                        decimal price = priceColIdx >= 0 ? Convert.ToDecimal(sRow[priceColIdx]) : 0;
                        string dateText = dateColIdx >= 0
                            ? Convert.ToDateTime(sRow[dateColIdx]).ToString("dd.MM.yyyy HH:mm")
                            : "Сеанс №" + sessionId;
                        string hallNum = hRow[2].ToString();

                        dtFiltered.Rows.Add(
                            sessionId,
                            dateText + " (Зал №" + hallNum + ")",
                            price
                        );
                        break;
                    }
                }
            }

            cmbSession.DisplayMember = "DisplayInfo";
            cmbSession.ValueMember = "SessionId";
            cmbSession.DataSource = dtFiltered;

            if (dtFiltered.Rows.Count == 0)
            {
                _currentPrice = 0;
                lblPrice.Text = "Цена: нет сеансов";
            }
            else
            {
                UpdatePrice();
            }
        }

        private void UpdatePrice()
        {
            DataRowView drv = cmbSession.SelectedItem as DataRowView;
            if (drv != null)
            {
                _currentPrice = Convert.ToDecimal(drv["Price"]);
                lblPrice.Text = $"Цена: {_currentPrice} руб.";
            }
            else
            {
                _currentPrice = 0;
                lblPrice.Text = "Цена: —";
            }
        }

        private void btnBuy_Click(object sender, EventArgs e)
        {
            if (cmbSession.SelectedValue == null || _currentPrice <= 0)
            {
                MessageBox.Show("Выберите доступный сеанс!");
                return;
            }

            int sessionId = Convert.ToInt32(cmbSession.SelectedValue);

            int seatNumber;
            if (!int.TryParse(numSeat.Text.Trim(), out seatNumber) || seatNumber <= 0 || seatNumber > 20)
            {
                MessageBox.Show("Введите номер места от 1 до 20!");
                return;
            }

            try
            {
                using (OleDbConnection conn = new OleDbConnection(GetConnectionString()))
                {
                    conn.Open();

                    // 1. Вставка в Заказы (берём все столбцы кроме первого счетчика)
                    DataTable schemaOrders = new DataTable();
                    new OleDbDataAdapter("SELECT TOP 1 * FROM [Заказы]", conn).Fill(schemaOrders);

                    var orderCols = new System.Collections.Generic.List<string>();
                    var orderVals = new System.Collections.Generic.List<string>();
                    var orderParams = new System.Collections.Generic.List<OleDbParameter>();

                    for (int i = 1; i < schemaOrders.Columns.Count; i++)
                    {
                        DataColumn col = schemaOrders.Columns[i];
                        orderCols.Add("[" + col.ColumnName + "]");
                        orderVals.Add("?");

                        if (col.DataType == typeof(DateTime))
                            orderParams.Add(new OleDbParameter("?", OleDbType.Date) { Value = DateTime.Now });
                        else if (col.DataType == typeof(string))
                            orderParams.Add(new OleDbParameter("?", OleDbType.VarWChar) { Value = "Оплачен" });
                        else
                            orderParams.Add(new OleDbParameter("?", OleDbType.Integer) { Value = _clientId });
                    }

                    string insertOrder = $"INSERT INTO [Заказы] ({string.Join(", ", orderCols)}) VALUES ({string.Join(", ", orderVals)})";
                    using (OleDbCommand cmdOrder = new OleDbCommand(insertOrder, conn))
                    {
                        cmdOrder.Parameters.AddRange(orderParams.ToArray());
                        cmdOrder.ExecuteNonQuery();
                    }

                    int orderId;
                    using (OleDbCommand cmdId = new OleDbCommand("SELECT @@IDENTITY", conn))
                    {
                        orderId = Convert.ToInt32(cmdId.ExecuteScalar());
                    }

                    // 2. Вставка в Билеты (автоматически подстраиваемся под количество столбцов)
                    DataTable schemaTickets = new DataTable();
                    new OleDbDataAdapter("SELECT TOP 1 * FROM [Билеты]", conn).Fill(schemaTickets);

                    var ticketCols = new System.Collections.Generic.List<string>();
                    var ticketVals = new System.Collections.Generic.List<string>();
                    var ticketParams = new System.Collections.Generic.List<OleDbParameter>();

                    for (int i = 1; i < schemaTickets.Columns.Count; i++)
                    {
                        DataColumn col = schemaTickets.Columns[i];
                        string lowerName = col.ColumnName.ToLower();
                        ticketCols.Add("[" + col.ColumnName + "]");
                        ticketVals.Add("?");

                        if (i == 1 || lowerName.Contains("заказ"))
                            ticketParams.Add(new OleDbParameter("?", OleDbType.Integer) { Value = orderId });
                        else if (i == 2 || lowerName.Contains("сеанс"))
                            ticketParams.Add(new OleDbParameter("?", OleDbType.Integer) { Value = sessionId });
                        else if (lowerName.Contains("цен") || col.DataType == typeof(decimal) || col.DataType == typeof(double))
                            ticketParams.Add(new OleDbParameter("?", OleDbType.Currency) { Value = _currentPrice });
                        else
                            ticketParams.Add(new OleDbParameter("?", OleDbType.Integer) { Value = seatNumber });
                    }

                    string insertTicket = $"INSERT INTO [Билеты] ({string.Join(", ", ticketCols)}) VALUES ({string.Join(", ", ticketVals)})";
                    using (OleDbCommand cmdTicket = new OleDbCommand(insertTicket, conn))
                    {
                        cmdTicket.Parameters.AddRange(ticketParams.ToArray());
                        cmdTicket.ExecuteNonQuery();
                    }
                }

                MessageBox.Show($"Билет успешно оформлен!\nФильм: {cmbFilm.Text}\nКинотеатр: {cmbCinema.Text}\nСеанс: {cmbSession.Text}\nМесто: {seatNumber}\nОплачено: {_currentPrice} руб.");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при оформлении билета:\n" + ex.Message);
            }
        }


    }
}
