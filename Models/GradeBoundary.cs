
    using System.ComponentModel.DataAnnotations;

    namespace StudentGradeManagement.Models;

    public class GradeBoundary
    {
        public int GradeBoundaryId { get; set; }

        public int GradingSchemeId { get; set; }

        public GradingScheme? GradingScheme { get; set; }

        [Required]
        [MaxLength(5)]
        public string Grade { get; set; } = string.Empty;

        [Range(0, 100)]
        public decimal MinimumPercentage { get; set; }

        [Range(0, 100)]
        public decimal MaximumPercentage { get; set; }

        [Range(0, 4)]
        public decimal GradePoint { get; set; }
    }
