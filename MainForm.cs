using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace ProductCRUD_Demo
{
    public class MainForm : Form
    {
        private readonly string connectionString =
            ConfigurationManager.ConnectionStrings["ProductDB"].ConnectionString;

        private TextBox txtName, txtCategory, txtPrice, txtQuantity;
        private DataGridView dgvProducts;
        private int selectedProductId = 0;

        public MainForm()
        {
            Text = "Product Management - CRUD Operation";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1000, 650);
            MinimumSize = new Size(900, 600);
            Font = new Font("Segoe UI", 10);
            BuildInterface();
            Load += (s, e) => LoadProducts();
        }

        private void BuildInterface()
        {
            Label heading = new Label {
                Text = "PRODUCT MANAGEMENT SYSTEM",
                Font = new Font("Segoe UI", 19, FontStyle.Bold),
                ForeColor = Color.DarkSlateBlue, AutoSize = true,
                Location = new Point(285, 20)
            };
            Controls.Add(heading);

            AddLabel("Product Name", 45, 90);
            txtName = AddTextBox(45, 118, 200);

            AddLabel("Category", 275, 90);
            txtCategory = AddTextBox(275, 118, 180);

            AddLabel("Price", 485, 90);
            txtPrice = AddTextBox(485, 118, 150);

            AddLabel("Quantity", 665, 90);
            txtQuantity = AddTextBox(665, 118, 150);

            AddButton("INSERT", 45, 175, Color.SeaGreen, InsertProduct);
            AddButton("UPDATE", 175, 175, Color.RoyalBlue, UpdateProduct);
            AddButton("DELETE", 305, 175, Color.IndianRed, DeleteProduct);
            AddButton("CLEAR", 435, 175, Color.DimGray, ClearFields);
            AddButton("REFRESH", 565, 175, Color.DarkCyan, LoadProducts);

            Label note = new Label {
                Text = "Tip: Select a row from the table to edit or delete a product.",
                AutoSize = true, ForeColor = Color.DimGray,
                Location = new Point(45, 230)
            };
            Controls.Add(note);

            dgvProducts = new DataGridView {
                Location = new Point(45, 270), Size = new Size(890, 300),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true, AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, BackgroundColor = Color.White,
                RowHeadersVisible = false
            };
            dgvProducts.CellClick += DgvProducts_CellClick;
            Controls.Add(dgvProducts);

            Label footer = new Label {
                Text = "CRUD: Create  |  Read  |  Update  |  Delete",
                AutoSize = true, ForeColor = Color.DarkSlateBlue,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(45, 585), Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            Controls.Add(footer);
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true });
        }

        private TextBox AddTextBox(int x, int y, int width)
        {
            TextBox box = new TextBox { Location = new Point(x, y), Width = width };
            Controls.Add(box);
            return box;
        }

        private void AddButton(string text, int x, int y, Color color, Action action)
        {
            Button button = new Button {
                Text = text, Location = new Point(x, y), Size = new Size(115, 38),
                BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => action();
            Controls.Add(button);
        }

        private void LoadProducts()
        {
            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT ProductID, ProductName, Category, Price, Quantity FROM Products ORDER BY ProductID", con))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvProducts.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load data. Check the SQL Server connection and run the SQL script first.\n\n" + ex.Message,
                    "Database Connection", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInput(out decimal price, out int quantity)
        {
            price = 0;
            quantity = 0;
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtCategory.Text))
            {
                MessageBox.Show("Please enter Product Name and Category.");
                return false;
            }
            if (!decimal.TryParse(txtPrice.Text, out price) || price < 0)
            {
                MessageBox.Show("Enter a valid price (0 or more).");
                return false;
            }
            if (!int.TryParse(txtQuantity.Text, out quantity) || quantity < 0)
            {
                MessageBox.Show("Enter a valid quantity (0 or more).");
                return false;
            }
            return true;
        }

        private void InsertProduct()
        {
            decimal price; int quantity;
            if (!ValidateInput(out price, out quantity)) return;

            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO Products (ProductName, Category, Price, Quantity) VALUES (@name, @category, @price, @quantity)", con))
                {
                    cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = txtName.Text.Trim();
                    cmd.Parameters.Add("@category", SqlDbType.NVarChar, 60).Value = txtCategory.Text.Trim();
                    cmd.Parameters.Add("@price", SqlDbType.Decimal).Value = price;
                    cmd.Parameters["@price"].Precision = 10; cmd.Parameters["@price"].Scale = 2;
                    cmd.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;
                    con.Open(); cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Product inserted successfully!");
                ClearFields(); LoadProducts();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        private void UpdateProduct()
        {
            if (selectedProductId == 0) { MessageBox.Show("Please select a product row first."); return; }
            decimal price; int quantity;
            if (!ValidateInput(out price, out quantity)) return;

            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(
                    "UPDATE Products SET ProductName=@name, Category=@category, Price=@price, Quantity=@quantity WHERE ProductID=@id", con))
                {
                    cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = txtName.Text.Trim();
                    cmd.Parameters.Add("@category", SqlDbType.NVarChar, 60).Value = txtCategory.Text.Trim();
                    cmd.Parameters.Add("@price", SqlDbType.Decimal).Value = price;
                    cmd.Parameters["@price"].Precision = 10; cmd.Parameters["@price"].Scale = 2;
                    cmd.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = selectedProductId;
                    con.Open(); cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Product updated successfully!");
                ClearFields(); LoadProducts();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        private void DeleteProduct()
        {
            if (selectedProductId == 0) { MessageBox.Show("Please select a product row first."); return; }
            if (MessageBox.Show("Are you sure you want to delete this product?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                using (SqlConnection con = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand("DELETE FROM Products WHERE ProductID=@id", con))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = selectedProductId;
                    con.Open(); cmd.ExecuteNonQuery();
                }
                MessageBox.Show("Product deleted successfully!");
                ClearFields(); LoadProducts();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        private void DgvProducts_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = dgvProducts.Rows[e.RowIndex];
            selectedProductId = Convert.ToInt32(row.Cells["ProductID"].Value);
            txtName.Text = Convert.ToString(row.Cells["ProductName"].Value);
            txtCategory.Text = Convert.ToString(row.Cells["Category"].Value);
            txtPrice.Text = Convert.ToString(row.Cells["Price"].Value);
            txtQuantity.Text = Convert.ToString(row.Cells["Quantity"].Value);
        }

        private void ClearFields()
        {
            selectedProductId = 0;
            txtName.Clear(); txtCategory.Clear(); txtPrice.Clear(); txtQuantity.Clear();
            dgvProducts.ClearSelection();
        }

        private void ShowError(Exception ex)
        {
            MessageBox.Show(ex.Message, "Operation Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
