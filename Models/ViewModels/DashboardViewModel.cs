namespace LostAndFoundSystem.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalLostItems { get; set; }
        public int TotalFoundItems { get; set; }
        public int TotalReturnedItems { get; set; }
        public int PendingApprovals { get; set; }
        public int PendingClaims { get; set; }
        public int TotalUsers { get; set; }
        public int TotalCategories { get; set; }

        public List<LostItem> RecentLostItems { get; set; } = new List<LostItem>();
        public List<FoundItem> RecentFoundItems { get; set; } = new List<FoundItem>();
        public List<Claim> RecentClaims { get; set; } = new List<Claim>();
    }
}
