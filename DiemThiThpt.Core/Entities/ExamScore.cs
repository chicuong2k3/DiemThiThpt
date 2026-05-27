namespace DiemThiThpt.Core.Entities;

public class ExamScore
{
    public string Sbd { get; set; } = string.Empty;
    public int Year { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public List<SubjectScore> Subjects { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SubjectScore
{
    public string Name { get; set; } = string.Empty;
    public double? Score { get; set; }
}
