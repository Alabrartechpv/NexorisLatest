using System;

namespace ModelClass.Master
{
    public sealed class SalesmanMasterModel
    {
        public int SalesmanId { get; set; }
        public string SalesmanName { get; set; }
        public int? UserId { get; set; }
        public string Phone { get; set; }
        public DateTime JoiningDate { get; set; } = DateTime.Today;
        public decimal CommissionPercent { get; set; }
        public decimal IncentivePercent { get; set; }
        public decimal SalesTarget { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
