namespace Application.DTOs.Places
{
    public class AddCommentRequestDto
    {
        public int IdPlace { get; set; }
        public string NameUser { get; set; } = string.Empty;
        public int Qualification { get; set; }
        public string Comment { get; set; } = string.Empty;
    }
}