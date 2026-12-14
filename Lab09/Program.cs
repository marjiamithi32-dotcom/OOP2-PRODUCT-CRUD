using System;
using System.Windows.Forms;
using ProductCRUD_Lab09.Data;
using ProductCRUD_Lab09.Forms;

namespace ProductCRUD_Lab09
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Db.EnsureSuperAdmin();
                Application.Run(new LoginForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database connection/setup error:\n\n" + ex.Message +
                    "\n\nCheck SQL Server name and database ProductCRUDDB.", "Startup Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
