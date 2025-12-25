namespace customVPN.Models
{
    public class ProtectedAppModel
    {
        public string DisplayName { get; set; } = "";
        public string ExecutablePath { get; set; } = "";
        public bool IsProtected { get; set; }
    }
}
