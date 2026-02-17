using System;
using System.Data;
using System.Data.SQLite; // ต้องติดตั้ง NuGet: System.Data.SQLite
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Product_Inventory_System
{
    public partial class Form1 : Form
    {
        // Connection String: ไฟล์ DB จะถูกสร้างในโฟลเดอร์ bin/Debug ของโปรเจกต์
        private string connectionString = "Data Source=Product.db;Version=3;";

        public Form1()
        {
            InitializeComponent();
            InitializeDatabase(); // สร้าง DB อัตโนมัติ
            SetupUI();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadData(); // โหลดข้อมูลเมื่อเปิด
        }

        // --- 1. Database Setup ---
        private void InitializeDatabase()
        {
            if (!File.Exists("Product.db"))
            {
                SQLiteConnection.CreateFile("Product.db");
            }

            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string sql = @"CREATE TABLE IF NOT EXISTS Products (
                                    ProductID TEXT PRIMARY KEY,
                                    ProductName TEXT,
                                    Category TEXT,
                                    UnitPrice REAL,
                                    Quantity INTEGER,
                                    Supplier TEXT,
                                    Status TEXT
                                   )";
                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error Creating DB: " + ex.Message);
                }
            }
        }

        private void SetupUI()
        {
            dgvProducts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvProducts.AllowUserToAddRows = false;
            dgvProducts.ReadOnly = true;
            dgvProducts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        // --- 2. CRUD Functions ---
        private void LoadData()
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string sql = "SELECT * FROM Products";
                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(sql, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgvProducts.DataSource = dt;
                    }
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        private void ExecuteQuery(string sql, string successMessage)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", txtProductID.Text.Trim());
                        cmd.Parameters.AddWithValue("@Name", txtProductName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Cat", cboCategory.Text.Trim());
                        // แปลงค่าตัวเลข ถ้าแปลงไม่ได้ให้เป็น 0
                        decimal.TryParse(txtUnitPrice.Text.Trim(), out decimal price);
                        int.TryParse(txtQuantity.Text.Trim(), out int qty);

                        cmd.Parameters.AddWithValue("@Price", price);
                        cmd.Parameters.AddWithValue("@Qty", qty);
                        cmd.Parameters.AddWithValue("@Sup", txtSupplier.Text.Trim());
                        cmd.Parameters.AddWithValue("@Stat", cboStatus.Text.Trim());

                        cmd.ExecuteNonQuery();
                    }
                    LoadData();
                    ClearInputs();
                    MessageBox.Show(successMessage);
                }
                catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
            }
        }

        // --- 3. Button Events ---
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;
            // เช็คซ้ำ
            if (CheckDuplicate(txtProductID.Text.Trim()))
            {
                MessageBox.Show("รหัสสินค้านี้มีอยู่แล้ว");
                return;
            }

            string sql = @"INSERT INTO Products (ProductID, ProductName, Category, UnitPrice, Quantity, Supplier, Status) 
                           VALUES (@ID, @Name, @Cat, @Price, @Qty, @Sup, @Stat)";
            ExecuteQuery(sql, "บันทึกเรียบร้อย");
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (!ValidateInput()) return;
            string sql = @"UPDATE Products 
                           SET ProductName=@Name, Category=@Cat, UnitPrice=@Price, Quantity=@Qty, Supplier=@Sup, Status=@Stat 
                           WHERE ProductID=@ID";
            ExecuteQuery(sql, "แก้ไขเรียบร้อย");
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            string id = txtProductID.Text.Trim();
            if (string.IsNullOrEmpty(id)) { MessageBox.Show("กรุณาเลือกรายการที่จะลบ"); return; }

            if (MessageBox.Show("ยืนยันการลบ?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string sql = "DELETE FROM Products WHERE ProductID=@ID";
                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ID", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadData();
                ClearInputs();
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearInputs();
        }

        private void dgvProducts_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvProducts.Rows[e.RowIndex];
                txtProductID.Text = row.Cells["ProductID"].Value.ToString();
                txtProductName.Text = row.Cells["ProductName"].Value.ToString();
                cboCategory.Text = row.Cells["Category"].Value.ToString();
                txtUnitPrice.Text = row.Cells["UnitPrice"].Value.ToString();
                txtQuantity.Text = row.Cells["Quantity"].Value.ToString();
                txtSupplier.Text = row.Cells["Supplier"].Value.ToString();
                cboStatus.Text = row.Cells["Status"].Value.ToString();

                txtProductID.Enabled = false; // ห้ามแก้ ID
            }
        }

        // --- 4. Utilities ---
        private void ClearInputs()
        {
            txtProductID.Clear();
            txtProductName.Clear();
            cboCategory.SelectedIndex = -1;
            txtUnitPrice.Clear();
            txtQuantity.Clear();
            txtSupplier.Clear();
            cboStatus.SelectedIndex = -1;
            txtProductID.Enabled = true;
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(txtProductID.Text) || string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                MessageBox.Show("กรุณากรอก รหัส และ ชื่อสินค้า");
                return false;
            }
            return true;
        }

        private bool CheckDuplicate(string id)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT COUNT(*) FROM Products WHERE ProductID=@ID";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", id);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }
    }
}