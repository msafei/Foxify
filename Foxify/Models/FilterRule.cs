namespace Foxify.Models
{
    public class FilterRule
    {
        public int ColumnIndex; // 0-based
        public string Mode;     // exact|contains|startsWith
        public string Value;    // may be ""
    }
}
