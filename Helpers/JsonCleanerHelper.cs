using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class JsonCleanerHelper
{
    public static string CleanCommas(string input)
    {
        // Replace 2+ commas with space
        input = Regex.Replace(input, ",{2,}", " ");
        // Replace remaining single commas with ", "
        input = Regex.Replace(input, "(?<!,),(?=[^,])", ", ");
        // Normalize whitespace
        input = Regex.Replace(input, @"\s+", " ");
        return input.Trim();
    }
}