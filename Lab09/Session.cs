using ProductCRUD_Lab09.Models;

namespace ProductCRUD_Lab09.Utils
{
    public static class Session
    {
        public static User CurrentUser { get; set; }
        public static void Logout() { CurrentUser = null; }
    }
}
