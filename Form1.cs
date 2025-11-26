using Microsoft.Data.SqlClient;
using System.Data;
using System.Windows.Forms;

namespace Student_Manager
{
    public partial class Form1 : Form
    {
        // Connection String - adjust server name as needed
        private static string connectionString = "Server=LAB11-A07\\SQLEXPRESS;Database=StudentManagerDB;User Id=sa;Password=Dbase_007;TrustServerCertificate=True";

        private DataTable dtStudents = new DataTable();
        private BindingSource bsStudents = new BindingSource();
        private SqlDataAdapter? daStudents;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadCitiesConnected();
            LoadStudentsDisconnected();
        }

        private void LoadCitiesConnected()
        {
            cmbCity.Items.Clear();
            string sql = "SELECT CityName FROM Cities ORDER BY CityName";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (!reader.IsDBNull(0))
                            {
                                cmbCity.Items.Add(reader.GetString(0));
                            }
                        }
                    }
                }
                if (cmbCity.Items.Count > 0)
                    cmbCity.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading cities: " + ex.Message);
            }
        }

        private void LoadStudentsDisconnected()
        {
            dtStudents.Clear();
            string sql = "SELECT StudentId, Name, Age, City FROM Students";

            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    daStudents = new SqlDataAdapter(sql, conn);
                    daStudents.Fill(dtStudents);

                    // Configure Primary Key for reliable editing
                    if (dtStudents.PrimaryKey.Length == 0 && dtStudents.Columns.Contains("StudentId"))
                    {
                        dtStudents.PrimaryKey = new DataColumn[] { dtStudents.Columns["StudentId"] };
                    }

                    // Bind to Grid
                    bsStudents.DataSource = dtStudents;
                    dgvStudents.DataSource = bsStudents;

                    // UI Tweaks
                    if (dgvStudents.Columns["StudentId"] != null)
                        dgvStudents.Columns["StudentId"].ReadOnly = true;

                    dgvStudents.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message);
            }
        }

        // --- BUTTON EVENT HANDLERS ---

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInputs(out string name, out int age, out string city)) return;

            string sql = "INSERT INTO Students (Name, Age, City) VALUES (@name, @age, @city)";

            ExecuteSql(sql, cmd =>
            {
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@age", age);
                cmd.Parameters.AddWithValue("@city", city);
            }, "Student added successfully.");
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvStudents.CurrentRow == null)
            {
                MessageBox.Show("Please select a student to update.");
                return;
            }

            DataRowView row = (DataRowView)dgvStudents.CurrentRow.DataBoundItem;
            int studentId = (int)row["StudentId"];

            if (!ValidateInputs(out string name, out int age, out string city)) return;

            string sql = "UPDATE Students SET Name = @name, Age = @age, City = @city WHERE StudentId = @id";

            ExecuteSql(sql, cmd =>
            {
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@age", age);
                cmd.Parameters.AddWithValue("@city", city);
                cmd.Parameters.AddWithValue("@id", studentId);
            }, "Student updated successfully.");
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvStudents.CurrentRow == null)
            {
                MessageBox.Show("Please select a student to delete.");
                return;
            }

            DataRowView row = (DataRowView)dgvStudents.CurrentRow.DataBoundItem;
            int studentId = (int)row["StudentId"];

            if (MessageBox.Show("Are you sure you want to delete the selected student?",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            string sql = "DELETE FROM Students WHERE StudentId = @id";

            ExecuteSql(sql, cmd =>
            {
                cmd.Parameters.AddWithValue("@id", studentId);
            }, "Student deleted successfully.");
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            if (daStudents == null)
            {
                LoadStudentsDisconnected();
                return;
            }

            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    daStudents.SelectCommand.Connection = conn;

                    using (var builder = new SqlCommandBuilder(daStudents))
                    {
                        daStudents.UpdateCommand = builder.GetUpdateCommand();
                        daStudents.InsertCommand = builder.GetInsertCommand();
                        daStudents.DeleteCommand = builder.GetDeleteCommand();

                        int updated = daStudents.Update(dtStudents);
                        MessageBox.Show($"{updated} changes saved to database.");

                        LoadStudentsDisconnected(); // Refresh
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving grid changes: " + ex.Message);
            }
        }

        // --- HELPER METHODS ---

        private void ExecuteSql(string sql, Action<SqlCommand> parameterizer, string successMessage)
        {
            try
            {
                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    parameterizer(cmd);
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        MessageBox.Show(successMessage);
                        LoadStudentsDisconnected();
                        ClearInputs();
                    }
                    else
                    {
                        MessageBox.Show("Operation completed but no rows were affected.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message);
            }
        }

        private bool ValidateInputs(out string name, out int age, out string city)
        {
            name = txtName.Text.Trim();
            city = cmbCity.Text.Trim();
            age = 0;

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Please enter a name.");
                txtName.Focus();
                return false;
            }

            if (!int.TryParse(txtAge.Text.Trim(), out age) || age < 5 || age > 100)
            {
                MessageBox.Show("Please enter a valid age (5-100).");
                txtAge.Focus();
                txtAge.SelectAll();
                return false;
            }

            if (string.IsNullOrWhiteSpace(city) || cmbCity.SelectedIndex == -1)
            {
                MessageBox.Show("Please select a city from the list.");
                cmbCity.Focus();
                return false;
            }

            return true;
        }

        private void ClearInputs()
        {
            txtName.Clear();
            txtAge.Clear();
            if (cmbCity.Items.Count > 0)
                cmbCity.SelectedIndex = 0;
        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void label5_Click(object sender, EventArgs e)
        {

        }
    }
}