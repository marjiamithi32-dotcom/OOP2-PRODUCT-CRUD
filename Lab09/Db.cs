using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using ProductCRUD_Lab09.Models;
using ProductCRUD_Lab09.Utils;

namespace ProductCRUD_Lab09.Data
{
    public static class Db
    {
        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ProductCRUDDB"].ConnectionString; }
        }

        public static SqlConnection GetConnection() { return new SqlConnection(ConnectionString); }

        public static void EnsureSuperAdmin()
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(
                "IF NOT EXISTS (SELECT 1 FROM Users WHERE Role=@role) " +
                "INSERT INTO Users(FullName,Username,Email,PasswordHash,Role,Status) " +
                "VALUES(@name,@username,@email,@hash,@role,'Active');", con))
            {
                cmd.Parameters.Add("@role", SqlDbType.VarChar, 20).Value = "SuperAdmin";
                cmd.Parameters.Add("@name", SqlDbType.VarChar, 100).Value = "System Administrator";
                cmd.Parameters.Add("@username", SqlDbType.VarChar, 50).Value = "admin";
                cmd.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = "admin@local.test";
                cmd.Parameters.Add("@hash", SqlDbType.VarChar, 64).Value = PasswordHasher.Hash("Admin@123");
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static User Login(string username, string password)
        {
            string sql = @"SELECT U.UserId,U.FullName,U.Username,U.Email,U.Role,U.Status,
                                  S.ShopId,S.ShopName
                           FROM Users U LEFT JOIN Shops S ON U.UserId=S.UserId
                           WHERE U.Username=@username AND U.PasswordHash=@hash";
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@username", SqlDbType.VarChar, 50).Value = username;
                cmd.Parameters.Add("@hash", SqlDbType.VarChar, 64).Value = PasswordHasher.Hash(password);
                con.Open();
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    string status = Convert.ToString(rd["Status"]);
                    if (!status.Equals("Active", StringComparison.OrdinalIgnoreCase))
                        throw new Exception(status == "Pending" ? "Your Shop Owner account is waiting for Super Admin approval." : "This account is not active.");
                    string role = Convert.ToString(rd["Role"]);
                    User user;
                    if (role == "SuperAdmin") user = new SuperAdmin();
                    else if (role == "ShopOwner") user = new ShopOwner { ShopId = rd["ShopId"] == DBNull.Value ? 0 : Convert.ToInt32(rd["ShopId"]), ShopName = Convert.ToString(rd["ShopName"]) };
                    else user = new Customer();
                    user.UserId = Convert.ToInt32(rd["UserId"]);
                    user.FullName = Convert.ToString(rd["FullName"]);
                    user.Username = Convert.ToString(rd["Username"]);
                    user.Email = Convert.ToString(rd["Email"]);
                    return user;
                }
            }
        }

        public static bool UsernameOrEmailExists(string username, string email)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Username=@u OR Email=@e", con))
            {
                cmd.Parameters.Add("@u", SqlDbType.VarChar, 50).Value = username;
                cmd.Parameters.Add("@e", SqlDbType.VarChar, 100).Value = email;
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public static void Register(string fullName, string username, string email, string password, string role, string shopName)
        {
            using (SqlConnection con = GetConnection())
            {
                con.Open();
                SqlTransaction tx = con.BeginTransaction();
                try
                {
                    string status = role == "ShopOwner" ? "Pending" : "Active";
                    int newUserId;
                    using (SqlCommand cmd = new SqlCommand(
                        "INSERT INTO Users(FullName,Username,Email,PasswordHash,Role,Status) " +
                        "VALUES(@n,@u,@e,@p,@r,@s); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                    {
                        cmd.Parameters.Add("@n", SqlDbType.VarChar, 100).Value = fullName;
                        cmd.Parameters.Add("@u", SqlDbType.VarChar, 50).Value = username;
                        cmd.Parameters.Add("@e", SqlDbType.VarChar, 100).Value = email;
                        cmd.Parameters.Add("@p", SqlDbType.VarChar, 64).Value = PasswordHasher.Hash(password);
                        cmd.Parameters.Add("@r", SqlDbType.VarChar, 20).Value = role;
                        cmd.Parameters.Add("@s", SqlDbType.VarChar, 20).Value = status;
                        newUserId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    if (role == "ShopOwner")
                    {
                        using (SqlCommand cmd = new SqlCommand("INSERT INTO Shops(UserId,ShopName) VALUES(@id,@shop)", con, tx))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = newUserId;
                            cmd.Parameters.Add("@shop", SqlDbType.VarChar, 100).Value = shopName;
                            cmd.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
                catch { tx.Rollback(); throw; }
            }
        }

        public static DataTable GetUsers()
        {
            using (SqlConnection con = GetConnection())
            using (SqlDataAdapter da = new SqlDataAdapter(
                "SELECT UserId,FullName,Username,Email,Role,Status FROM Users ORDER BY UserId", con))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static void UpdateUserStatus(int userId, string status)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand("UPDATE Users SET Status=@s WHERE UserId=@id AND Role<>'SuperAdmin'", con))
            {
                cmd.Parameters.Add("@s", SqlDbType.VarChar, 20).Value = status;
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = userId;
                con.Open();
                if (cmd.ExecuteNonQuery() == 0) throw new Exception("No eligible account was updated.");
            }
        }

        public static DataTable GetProducts()
        {
            using (SqlConnection con = GetConnection())
            using (SqlDataAdapter da = new SqlDataAdapter("SELECT ProductID,ProductName,Category,Price,Quantity FROM Products ORDER BY ProductID DESC", con))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static void AddProduct(string name, string category, decimal price, int quantity)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand("INSERT INTO Products(ProductName,Category,Price,Quantity) VALUES(@n,@c,@p,@q)", con))
            {
                cmd.Parameters.Add("@n", SqlDbType.VarChar, 100).Value = name;
                cmd.Parameters.Add("@c", SqlDbType.VarChar, 100).Value = category;
                cmd.Parameters.Add("@p", SqlDbType.Decimal).Value = price;
                cmd.Parameters["@p"].Precision = 10; cmd.Parameters["@p"].Scale = 2;
                cmd.Parameters.Add("@q", SqlDbType.Int).Value = quantity;
                con.Open(); cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteProduct(int id)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM Products WHERE ProductID=@id", con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                con.Open(); cmd.ExecuteNonQuery();
            }
        }

        public static DataTable UnsafeInjectionDemo(string username)
        {
            using (SqlConnection con = GetConnection())
            using (SqlDataAdapter da = new SqlDataAdapter(
                "SELECT UserId,Username,Role,Status FROM Users WHERE Username='" + username + "'", con))
            {
                DataTable dt = new DataTable(); da.Fill(dt); return dt;
            }
        }

        public static DataTable SafeInjectionDemo(string username)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand("SELECT UserId,Username,Role,Status FROM Users WHERE Username=@u", con))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@u", SqlDbType.VarChar, 50).Value = username;
                DataTable dt = new DataTable(); da.Fill(dt); return dt;
            }
        }
    }
}
