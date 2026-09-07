namespace Application.DTOs.Authentication
{
    public class WorkersPageSummaryDto
    {
        public int SuperAdminsCount { get; set; }
        public int ContentEditorsCount { get; set; }
        public int SupportStaffCount { get; set; }
        public List<RoleLookupDto> Roles { get; set; } = new();
        public List<AccountStateLookupDto> AccountStates { get; set; } = new();
    }

    public class RoleLookupDto
    {
        public int IdRole { get; set; }
        public string RoleName { get; set; } = string.Empty;
    }

    public class AccountStateLookupDto
    {
        public int IdAccountState { get; set; }
        public string StateName { get; set; } = string.Empty;
    }
}