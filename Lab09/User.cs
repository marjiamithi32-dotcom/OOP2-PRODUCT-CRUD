using System.Windows.Forms;
using ProductCRUD_Lab09.Forms;

namespace ProductCRUD_Lab09.Models
{
    public abstract class User
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public abstract string Role { get; }
        public abstract Form CreateDashboard();
    }

    public class SuperAdmin : User
    {
        public override string Role { get { return "SuperAdmin"; } }
        public override Form CreateDashboard() { return new SuperAdminForm(); }
    }

    public class ShopOwner : User
    {
        public int ShopId { get; set; }
        public string ShopName { get; set; }
        public override string Role { get { return "ShopOwner"; } }
        public override Form CreateDashboard() { return new ShopOwnerForm(); }
    }

    public class Customer : User
    {
        public override string Role { get { return "Customer"; } }
        public override Form CreateDashboard() { return new CustomerForm(); }
    }
}
