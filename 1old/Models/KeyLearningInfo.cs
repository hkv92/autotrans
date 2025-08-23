namespace AutoTrans.POC.Models
{
    /// <summary>
    /// Model cho Fn Key Learning POC
    /// </summary>
    public class KeyLearningInfo
    {
        public int VirtualKeyCode { get; set; }
        public string KeyName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public bool IsLearned { get; set; }
        public DateTime LearnedAt { get; set; }
        
        /// <summary>
        /// Laptop brand để track compatibility
        /// </summary>
        public string LaptopBrand { get; set; } = string.Empty; // HP, Dell, Lenovo, ASUS
        
        /// <summary>
        /// Success rate cho tracking reliability
        /// </summary>
        public double SuccessRate { get; set; } = 0.0;
    }
}
