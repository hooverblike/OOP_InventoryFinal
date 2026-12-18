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
using BCrypt.Net;

namespace SemesterProject
{
    public partial class FormLogin : Form
    {
        private readonly string connectionstring = @"Data Source=.\HOOVERSQLEXPRESS;Initial Catalog=InventoryDB;Integrated Security=True;Connect Timeout=30;Encrypt=True;TrustServerCertificate=True;ApplicationIntent=ReadWrite;MultiSubnetFailover=False;";
        public FormLogin()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtUsername.Text))
            {
                MessageBox.Show("You must enter a username!", "Empty Username", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (string.IsNullOrEmpty(txtPassword.Text))
            {
                MessageBox.Show("You must enter a password!", "Empty Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else
            {
                string query = "SELECT password FROM users WHERE username = @username";
                try
                {
                    using (SqlConnection connection = new SqlConnection(connectionstring))
                    using (SqlCommand cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@username", txtUsername.Text);

                        connection.Open();
                        object result = cmd.ExecuteScalar();

                        if (result != null && result != DBNull.Value)
                        {
                            string storedHash = result.ToString().Trim();

                            if (BCrypt.Net.BCrypt.Verify(txtPassword.Text, storedHash))
                            {
                                this.Hide();
                                using (InventoryDashboard dashForm = new InventoryDashboard())
                                {
                                    dashForm.ShowDialog();
                                }
                                this.Show();
                                return;
                            }
                        }

                        MessageBox.Show("Incorrect username and/or password!", "Login Fail", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (SaltParseException)
                {
                    MessageBox.Show("The stored password hash is invalid.", "Authentication Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to connect to database!\n" + ex, "Critical Failure", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}