using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace SemesterProject
{
    public partial class InventoryDashboard : Form
    {
        private string connectionstring = @"Data Source=.\HOOVERSQLEXPRESS;Initial Catalog=InventoryDB;Integrated Security=True;Connect Timeout=30;Encrypt=True;TrustServerCertificate=True;ApplicationIntent=ReadWrite;MultiSubnetFailover=False;";

        public InventoryDashboard()
        {
            InitializeComponent();
        }

        //Products Section
        private void btnAddProduct_Click(object sender, EventArgs e)
        {
            string name = txtProductName.Text.Trim();
            string category = cbCategory.Text.Trim();
            string description = rtbProductDescription.Text.Trim();
            float price = (float)numericProductPrice.Value;

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
            {
                MessageBox.Show("Product name and category are required.");
                return;
            }

            if (price < 0)
            {
                MessageBox.Show("Enter a valid non-negative price.");
                return;
            }

            Product newProduct = new Product(name, category, price, description);

            const string query = @"
                INSERT INTO Products ([name], [description], category, unit_price)
                VALUES (@name, @description, @category, @price);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@name", SqlDbType.VarChar, 255).Value = newProduct.Name;
                    cmd.Parameters.Add("@category", SqlDbType.VarChar, 255).Value = newProduct.Category;
                    cmd.Parameters.Add("@price", SqlDbType.Money).Value = Convert.ToDecimal(newProduct.Price);
                    cmd.Parameters.Add("@description", SqlDbType.VarChar, 800).Value =
                        string.IsNullOrWhiteSpace(newProduct.Description)
                            ? (object)DBNull.Value
                            : newProduct.Description;

                    conn.Open();
                    newProduct.ProductId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                MessageBox.Show($"Product added (ID: {newProduct.ProductId}):\n\n{newProduct}");
                txtProductName.Clear();
                cbCategory.SelectedIndex = -1;
                cbCategory.Text = string.Empty;
                numericProductPrice.Value = numericProductPrice.Minimum;
                rtbProductDescription.Clear();
                btnDgvProductRefresh_Click(sender, e);
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error adding product: {ex.Message}");
            }
        }

        private void btnUpdateProduct_Click(object sender, EventArgs e)
        {
            int productId = (int)numProductID.Value;
            if (productId <= 0)
            {
                MessageBox.Show("Select a valid Product ID to update.");
                return;
            }

            string name = txtUProductName.Text.Trim();
            string category = cbUProductCategory.Text.Trim();
            string description = rtbUProductDescription.Text.Trim();
            float price = (float)numUProductPrice.Value;

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category))
            {
                MessageBox.Show("Product name and category are required.");
                return;
            }

            if (price < 0)
            {
                MessageBox.Show("Enter a valid non-negative price.");
                return;
            }

            Product updatedProduct = new Product(name, category, price, description, productId);

            const string query = @"
                UPDATE Products
                SET [name] = @name,
                    [description] = @description,
                    category = @category,
                    unit_price = @price
                WHERE productid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = updatedProduct.ProductId;
                    cmd.Parameters.Add("@name", SqlDbType.VarChar, 255).Value = updatedProduct.Name;
                    cmd.Parameters.Add("@category", SqlDbType.VarChar, 255).Value = updatedProduct.Category;
                    cmd.Parameters.Add("@price", SqlDbType.Money).Value = Convert.ToDecimal(updatedProduct.Price);
                    cmd.Parameters.Add("@description", SqlDbType.VarChar, 800).Value =
                        string.IsNullOrWhiteSpace(updatedProduct.Description)
                            ? (object)DBNull.Value
                            : updatedProduct.Description;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show($"Product ID {updatedProduct.ProductId} updated:\n\n{updatedProduct}");
                        btnDgvProductRefresh_Click(sender, e);
                    }
                    else
                    {
                        MessageBox.Show($"No product found with ID {updatedProduct.ProductId}.");
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error updating product: {ex.Message}");
            }
        }

        private void btnDeleteProduct_Click(object sender, EventArgs e)
        {
            int productId = (int)numProductID.Value;
            if (productId <= 0)
            {
                MessageBox.Show("Select a valid Product ID to delete.");
                return;
            }

            Product productToDelete = null;

            const string selectQuery = @"
                SELECT productid, [name], [description], category, unit_price
                FROM Products
                WHERE productid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(selectQuery, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = productId;

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int id = reader.GetInt32(reader.GetOrdinal("productid"));
                            string name = reader.GetString(reader.GetOrdinal("name"));
                            string category = reader.GetString(reader.GetOrdinal("category"));
                            float price = Convert.ToSingle(reader.GetDecimal(reader.GetOrdinal("unit_price")));
                            string description = reader.IsDBNull(reader.GetOrdinal("description"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("description"));

                            productToDelete = new Product(name, category, price, description, id);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error looking up product to delete: {ex.Message}");
                return;
            }

            if (productToDelete == null)
            {
                MessageBox.Show($"No product found with ID {productId}.");
                return;
            }

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to delete Product ID {productToDelete.ProductId}?\n\n{productToDelete}",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
                return;

            const string deleteQuery = "DELETE FROM Products WHERE productid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = productToDelete.ProductId;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show($"Product ID {productToDelete.ProductId} deleted.");
                        txtUProductName.Clear();
                        cbUProductCategory.SelectedIndex = -1;
                        cbUProductCategory.Text = string.Empty;
                        numUProductPrice.Value = numUProductPrice.Minimum;
                        rtbUProductDescription.Clear();
                        btnDgvProductRefresh_Click(sender, e);
                    }
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    MessageBox.Show("Cannot delete this product because it is referenced in StockOnHand.");
                }
                else
                {
                    MessageBox.Show($"Error deleting product: {ex.Message}");
                }
            }
        }

        private void btnDgvProductRefresh_Click(object sender, EventArgs e)
        {
            const string query = @"
                SELECT productid, [name], [description], category, unit_price
                FROM Products
                ORDER BY productid;";

            List<Product> products = new List<Product>();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32(reader.GetOrdinal("productid"));
                            string name = reader.GetString(reader.GetOrdinal("name"));
                            string category = reader.GetString(reader.GetOrdinal("category"));
                            float price = Convert.ToSingle(reader.GetDecimal(reader.GetOrdinal("unit_price")));
                            string description = reader.IsDBNull(reader.GetOrdinal("description"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("description"));

                            products.Add(new Product(name, category, price, description, id));
                        }
                    }
                }

                dgvProducts.DataSource = null;
                dgvProducts.DataSource = products;
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error loading products: {ex.Message}");
            }
        }

        private void numProductID_ValueChanged(object sender, EventArgs e)
        {
            int productId = (int)numProductID.Value;
            if (productId <= 0)
            {
                txtUProductName.Clear();
                cbUProductCategory.SelectedIndex = -1;
                cbUProductCategory.Text = string.Empty;
                numUProductPrice.Value = numUProductPrice.Minimum;
                rtbUProductDescription.Clear();
                return;
            }

            const string query = @"
                SELECT productid, [name], [description], category, unit_price
                FROM Products
                WHERE productid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = productId;

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int id = reader.GetInt32(reader.GetOrdinal("productid"));
                            string name = reader.GetString(reader.GetOrdinal("name"));
                            string category = reader.GetString(reader.GetOrdinal("category"));
                            float price = Convert.ToSingle(reader.GetDecimal(reader.GetOrdinal("unit_price")));
                            string description = reader.IsDBNull(reader.GetOrdinal("description"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("description"));

                            Product product = new Product(name, category, price, description, id);

                            txtUProductName.Text = product.Name;
                            cbUProductCategory.Text = product.Category;

                            decimal priceValue = Convert.ToDecimal(product.Price);
                            if (priceValue > numUProductPrice.Maximum) numUProductPrice.Maximum = priceValue;
                            if (priceValue < numUProductPrice.Minimum) numUProductPrice.Minimum = priceValue;
                            numUProductPrice.Value = priceValue;

                            rtbUProductDescription.Text = product.Description;
                        }
                        else
                        {
                            txtUProductName.Clear();
                            cbUProductCategory.SelectedIndex = -1;
                            cbUProductCategory.Text = string.Empty;
                            numUProductPrice.Value = numUProductPrice.Minimum;
                            rtbUProductDescription.Clear();
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error looking up product: {ex.Message}");
            }
        }

        //Locations Section
        private void btnLocAdd_Click(object sender, EventArgs e)
        {
            string name = txtLocName.Text.Trim();
            string address = txtLocAddress.Text.Trim();
            string type = cbLocType.Text.Trim();
            string officeNumber = txtLocOfficeNum.Text.Trim();
            string floorNumber = txtLocFloorNum.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(type))
            {
                MessageBox.Show("Location name, address, and type are required.");
                return;
            }

            Location newLocation;
            if (type.Equals("Office", StringComparison.OrdinalIgnoreCase))
            {
                newLocation = new Office(name, address, type, officeNumber, floorNumber);
            }
            else
            {
                newLocation = new Location(name, address, type);
            }

            const string query = @"
        INSERT INTO Locations ([name], [address], [type], office_number, floor_number)
        VALUES (@name, @address, @type, @officeNumber, @floorNumber);
        SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@name", SqlDbType.VarChar, 255).Value = newLocation.Name;
                    cmd.Parameters.Add("@address", SqlDbType.VarChar, 255).Value = newLocation.Address;
                    cmd.Parameters.Add("@type", SqlDbType.VarChar, 255).Value = newLocation.Type;

                    if (newLocation is Office office)
                    {
                        cmd.Parameters.Add("@officeNumber", SqlDbType.VarChar, 100).Value =
                            string.IsNullOrWhiteSpace(office.OfficeNumber)
                                ? (object)DBNull.Value
                                : office.OfficeNumber;

                        cmd.Parameters.Add("@floorNumber", SqlDbType.VarChar, 100).Value =
                            string.IsNullOrWhiteSpace(office.FloorNumber)
                                ? (object)DBNull.Value
                                : office.FloorNumber;
                    }
                    else
                    {
                        cmd.Parameters.Add("@officeNumber", SqlDbType.VarChar, 100).Value = DBNull.Value;
                        cmd.Parameters.Add("@floorNumber", SqlDbType.VarChar, 100).Value = DBNull.Value;
                    }

                    conn.Open();
                    newLocation.LocationId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                MessageBox.Show($"Location added (ID: {newLocation.LocationId}):\n\n{newLocation}");

                txtLocName.Clear();
                txtLocAddress.Clear();
                cbLocType.SelectedIndex = -1;
                cbLocType.Text = string.Empty;
                txtLocOfficeNum.Clear();
                txtLocFloorNum.Clear();
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error adding location: {ex.Message}");
            }

        }

        private void btnLocUpdate_Click(object sender, EventArgs e)
        {
            int locationId = (int)numLocID.Value;
            if (locationId <= 0)
            {
                MessageBox.Show("Select a valid Location ID to update.");
                return;
            }

            string name = txtLocUName.Text.Trim();
            string address = txtLocUAddress.Text.Trim();
            string type = cbLocUType.Text.Trim();
            string officeNumber = txtLocUOfficeNum.Text.Trim();
            string floorNumber = txtLocUFloorNum.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(type))
            {
                MessageBox.Show("Location name, address, and type are required.");
                return;
            }

            Location updatedLocation;
            if (type.Equals("Office", StringComparison.OrdinalIgnoreCase))
            {
                updatedLocation = new Office(name, address, type, officeNumber, floorNumber, locationId);
            }
            else
            {
                updatedLocation = new Location(name, address, type, locationId);
            }

            const string query = @"
                UPDATE Locations
                SET [name] = @name,
                    [address] = @address,
                    [type] = @type,
                    office_number = @officeNumber,
                    floor_number = @floorNumber
                WHERE locationid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = updatedLocation.LocationId;
                    cmd.Parameters.Add("@name", SqlDbType.VarChar, 255).Value = updatedLocation.Name;
                    cmd.Parameters.Add("@address", SqlDbType.VarChar, 255).Value = updatedLocation.Address;
                    cmd.Parameters.Add("@type", SqlDbType.VarChar, 255).Value = updatedLocation.Type;

                    if (updatedLocation is Office office)
                    {
                        cmd.Parameters.Add("@officeNumber", SqlDbType.VarChar, 100).Value =
                            string.IsNullOrWhiteSpace(office.OfficeNumber)
                                ? (object)DBNull.Value
                                : office.OfficeNumber;

                        cmd.Parameters.Add("@floorNumber", SqlDbType.VarChar, 100).Value =
                            string.IsNullOrWhiteSpace(office.FloorNumber)
                                ? (object)DBNull.Value
                                : office.FloorNumber;
                    }
                    else
                    {
                        cmd.Parameters.Add("@officeNumber", SqlDbType.VarChar, 100).Value = DBNull.Value;
                        cmd.Parameters.Add("@floorNumber", SqlDbType.VarChar, 100).Value = DBNull.Value;
                    }

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show($"Location ID {updatedLocation.LocationId} updated:\n\n{updatedLocation}");
                    }
                    else
                    {
                        MessageBox.Show($"No location found with ID {updatedLocation.LocationId}.");
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error updating location: {ex.Message}");
            }
        }

        private void btnLocDelete_Click(object sender, EventArgs e)
        {
            int locationId = (int)numLocID.Value;
            if (locationId <= 0)
            {
                MessageBox.Show("Select a valid Location ID to delete.");
                return;
            }

            Location locationToDelete = null;

            const string selectQuery = @"
                SELECT locationid, [name], [address], [type], office_number, floor_number
                FROM Locations
                WHERE locationid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(selectQuery, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = locationId;

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int id = reader.GetInt32(reader.GetOrdinal("locationid"));
                            string name = reader.GetString(reader.GetOrdinal("name"));
                            string address = reader.GetString(reader.GetOrdinal("address"));
                            string type = reader.GetString(reader.GetOrdinal("type"));
                            string officeNumber = reader.IsDBNull(reader.GetOrdinal("office_number"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("office_number"));
                            string floorNumber = reader.IsDBNull(reader.GetOrdinal("floor_number"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("floor_number"));

                            if (type.Equals("Office", StringComparison.OrdinalIgnoreCase))
                            {
                                locationToDelete = new Office(name, address, type, officeNumber, floorNumber, id);
                            }
                            else
                            {
                                locationToDelete = new Location(name, address, type, id);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error looking up location to delete: {ex.Message}");
                return;
            }

            if (locationToDelete == null)
            {
                MessageBox.Show($"No location found with ID {locationId}.");
                return;
            }

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to delete Location ID {locationToDelete.LocationId}?\n\n{locationToDelete}",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
                return;

            const string deleteQuery = "DELETE FROM Locations WHERE locationid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = locationToDelete.LocationId;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show($"Location ID {locationToDelete.LocationId} deleted.");
                        txtLocUName.Clear();
                        txtLocUAddress.Clear();
                        cbLocUType.SelectedIndex = -1;
                        cbLocUType.Text = string.Empty;
                        txtLocUOfficeNum.Clear();
                        txtLocUFloorNum.Clear();
                    }
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    MessageBox.Show("Cannot delete this location because it is referenced in StockOnHand.");
                }
                else
                {
                    MessageBox.Show($"Error deleting location: {ex.Message}");
                }
            }
        }

        private void numLocID_ValueChanged(object sender, EventArgs e)
        {
            int locationId = (int)numLocID.Value;
            if (locationId <= 0)
            {
                txtLocUName.Clear();
                txtLocUAddress.Clear();
                cbLocUType.SelectedIndex = -1;
                cbLocUType.Text = string.Empty;
                txtLocUOfficeNum.Clear();
                txtLocUFloorNum.Clear();
                return;
            }

            const string query = @"
                SELECT locationid, [name], [address], [type], office_number, floor_number
                FROM Locations
                WHERE locationid = @id;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = locationId;

                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int id = reader.GetInt32(reader.GetOrdinal("locationid"));
                            string name = reader.GetString(reader.GetOrdinal("name"));
                            string address = reader.GetString(reader.GetOrdinal("address"));
                            string type = reader.GetString(reader.GetOrdinal("type"));
                            string officeNumber = reader.IsDBNull(reader.GetOrdinal("office_number"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("office_number"));
                            string floorNumber = reader.IsDBNull(reader.GetOrdinal("floor_number"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("floor_number"));

                            Location location;
                            if (type.Equals("Office", StringComparison.OrdinalIgnoreCase))
                            {
                                location = new Office(name, address, type, officeNumber, floorNumber, id);
                            }
                            else
                            {
                                location = new Location(name, address, type, id);
                            }

                            txtLocUName.Text = location.Name;
                            txtLocUAddress.Text = location.Address;
                            cbLocUType.Text = location.Type;

                            if (location is Office office)
                            {
                                txtLocUOfficeNum.Text = office.OfficeNumber;
                                txtLocUFloorNum.Text = office.FloorNumber;
                            }
                            else
                            {
                                txtLocUOfficeNum.Clear();
                                txtLocUFloorNum.Clear();
                            }
                        }
                        else
                        {
                            txtLocUName.Clear();
                            txtLocUAddress.Clear();
                            cbLocUType.SelectedIndex = -1;
                            cbLocUType.Text = string.Empty;
                            txtLocUOfficeNum.Clear();
                            txtLocUFloorNum.Clear();
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error looking up location: {ex.Message}");
            }
        }

        private void btnLocRefresh_Click(object sender, EventArgs e)
        {
            const string query = @"
                SELECT locationid, [name], [address], [type], office_number, floor_number
                FROM Locations
                ORDER BY locationid;";

            List<Location> locations = new List<Location>();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32(reader.GetOrdinal("locationid"));
                            string name = reader.GetString(reader.GetOrdinal("name"));
                            string address = reader.GetString(reader.GetOrdinal("address"));
                            string type = reader.GetString(reader.GetOrdinal("type"));
                            string officeNumber = reader.IsDBNull(reader.GetOrdinal("office_number"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("office_number"));
                            string floorNumber = reader.IsDBNull(reader.GetOrdinal("floor_number"))
                                ? string.Empty
                                : reader.GetString(reader.GetOrdinal("floor_number"));

                            if (type.Equals("Office", StringComparison.OrdinalIgnoreCase))
                            {
                                locations.Add(new Office(name, address, type, officeNumber, floorNumber, id));
                            }
                            else
                            {
                                locations.Add(new Location(name, address, type, id));
                            }
                        }
                    }
                }

                dgvLocations.DataSource = null;
                dgvLocations.DataSource = locations.Select(loc => new
                {
                    loc.LocationId,
                    loc.Name,
                    loc.Address,
                    loc.Type,
                    OfficeNumber = (loc as Office)?.OfficeNumber ?? string.Empty,
                    FloorNumber = (loc as Office)?.FloorNumber ?? string.Empty
                }).ToList();
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error loading locations: {ex.Message}");
            }
        }

        //Stock Section
        private void btnAddStock_Click(object sender, EventArgs e)
        {
            int productId = (int)numStockProdID.Value;
            int locationId = (int)numStockLocID.Value;
            int quantity = (int)numStockQuantity.Value;

            if (productId <= 0 || locationId <= 0)
            {
                MessageBox.Show("Select a valid Product ID and Location ID.");
                return;
            }

            if (quantity <= 0)
            {
                MessageBox.Show("Quantity must be greater than 0.");
                return;
            }

            const string checkQuery = @"
                SELECT quantity
                FROM StockOnHand
                WHERE productid = @productId AND locationid = @locationId;";

            const string updateQuery = @"
                UPDATE StockOnHand
                SET quantity = quantity + @quantity
                WHERE productid = @productId AND locationid = @locationId;";

            const string insertQuery = @"
                INSERT INTO StockOnHand (productid, locationid, quantity)
                VALUES (@productId, @locationId, @quantity);";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                {
                    conn.Open();

                    object existingResult;
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                        checkCmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;

                        existingResult = checkCmd.ExecuteScalar();
                    }

                    if (existingResult != null && existingResult != DBNull.Value)
                    {
                        int existingQuantity = Convert.ToInt32(existingResult);

                        using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                        {
                            updateCmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                            updateCmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;
                            updateCmd.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;

                            updateCmd.ExecuteNonQuery();
                        }

                        MessageBox.Show(
                            $"Existing stock found for Product ID {productId} at Location ID {locationId}.\n" +
                            $"Quantity updated from {existingQuantity} to {existingQuantity + quantity}.");
                    }
                    else
                    {
                        using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                        {
                            insertCmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                            insertCmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;
                            insertCmd.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;

                            insertCmd.ExecuteNonQuery();
                        }

                        MessageBox.Show(
                            $"Stock added:\nProduct ID: {productId}\nLocation ID: {locationId}\nQuantity: {quantity}");
                    }
                }

                numStockQuantity.Value = numStockQuantity.Minimum;
            }
            catch (SqlException ex)
            {
                if (ex.Number == 547)
                {
                    MessageBox.Show("Invalid Product ID or Location ID. Make sure both exist before adding stock.");
                }
                else
                {
                    MessageBox.Show($"Error adding stock: {ex.Message}");
                }
            }
        }

        private void btnStockUpdate_Click(object sender, EventArgs e)
        {
            int productId = (int)numStockUProdID.Value;
            int locationId = (int)numStockULocID.Value;
            int quantity = (int)numStockUQuantity.Value;

            if (productId <= 0 || locationId <= 0)
            {
                MessageBox.Show("Select a valid Product ID and Location ID to update.");
                return;
            }

            if (quantity < 0)
            {
                MessageBox.Show("Quantity cannot be negative.");
                return;
            }

            const string query = @"
                UPDATE StockOnHand
                SET quantity = @quantity
                WHERE productid = @productId AND locationid = @locationId;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                    cmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;
                    cmd.Parameters.Add("@quantity", SqlDbType.Int).Value = quantity;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show(
                            $"Stock updated:\nProduct ID: {productId}\nLocation ID: {locationId}\nNew Quantity: {quantity}");
                    }
                    else
                    {
                        MessageBox.Show($"No stock record found for Product ID {productId} at Location ID {locationId}.");
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error updating stock: {ex.Message}");
            }
        }

        private void btnStockDelete_Click(object sender, EventArgs e)
        {
            int productId = (int)numStockUProdID.Value;
            int locationId = (int)numStockULocID.Value;

            if (productId <= 0 || locationId <= 0)
            {
                MessageBox.Show("Select a valid Product ID and Location ID to delete.");
                return;
            }

            object existingResult;

            const string selectQuery = @"
                SELECT quantity
                FROM StockOnHand
                WHERE productid = @productId AND locationid = @locationId;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(selectQuery, conn))
                {
                    cmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                    cmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;

                    conn.Open();
                    existingResult = cmd.ExecuteScalar();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error looking up stock record to delete: {ex.Message}");
                return;
            }

            if (existingResult == null || existingResult == DBNull.Value)
            {
                MessageBox.Show($"No stock record found for Product ID {productId} at Location ID {locationId}.");
                return;
            }

            int currentQuantity = Convert.ToInt32(existingResult);

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to delete this stock record?\n\nProduct ID: {productId}\nLocation ID: {locationId}\nQuantity: {currentQuantity}",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
                return;

            const string deleteQuery = @"
                DELETE FROM StockOnHand
                WHERE productid = @productId AND locationid = @locationId;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                {
                    cmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                    cmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show($"Stock record for Product ID {productId} at Location ID {locationId} deleted.");
                        numStockUQuantity.Value = numStockUQuantity.Minimum;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error deleting stock: {ex.Message}");
            }
        }

        private void btnStocksRefresh_Click(object sender, EventArgs e)
        {
            const string query = @"
                SELECT 
                    s.productid AS [Product ID],
                    p.[name] AS [Product Name],
                    s.locationid AS [Location ID],
                    l.[name] AS [Location Name],
                    s.quantity AS [Quantity]
                FROM StockOnHand s
                INNER JOIN Products p ON s.productid = p.productid
                INNER JOIN Locations l ON s.locationid = l.locationid
                ORDER BY s.productid, s.locationid;";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                {
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dgvStocks.DataSource = null;
                    dgvStocks.DataSource = dt;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error loading stock records: {ex.Message}");
            }
        }

        private void numStockUProdID_ValueChanged(object sender, EventArgs e)
        {
            int productId = (int)numStockUProdID.Value;
            int locationId = (int)numStockULocID.Value;
            if (productId <= 0 || locationId <= 0)
            {
                numStockUQuantity.Value = numStockUQuantity.Minimum;
                return;
            }
            const string query = @"
                SELECT quantity
                FROM StockOnHand
                WHERE productid = @productId AND locationid = @locationId;";
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionstring))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@productId", SqlDbType.Int).Value = productId;
                    cmd.Parameters.Add("@locationId", SqlDbType.Int).Value = locationId;
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        numStockUQuantity.Value = Convert.ToDecimal(result);
                    }
                    else
                    {
                        numStockUQuantity.Value = numStockUQuantity.Minimum;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Error looking up stock quantity: {ex.Message}");
            }
        }

        //Genereal stuffz
        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnAppQuit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}