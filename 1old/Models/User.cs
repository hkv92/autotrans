namespace AutoTrans.POC.Models
{
    /// <summary>
    /// User model cho Database POC
    /// </summary>
    public class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string AccountType { get; set; } = "trial"; // "trial" | "pro"
        public string Status { get; set; } = "active"; // "active" | "pending"
        public DateTime TrialStartTime { get; set; }
        public int TrialMinutesRemaining { get; set; }
    }
}
