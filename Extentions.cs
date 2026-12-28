using System;
using System.Collections.Generic;
using System.Text;

namespace Kesco.Lib.Web.ConvertExtention
{
  
    public static class DataTypeExtensions
    {
        #region Methods

        public static string Left(string str, int length)
        {
            str = (str ?? string.Empty);
            return str.Substring(0, Math.Min(length, str.Length));
        }

        public static string Right(string str, int length)
        {
            str = (str ?? string.Empty);
            return (str.Length >= length)
                ? str.Substring(str.Length - length, length)
                : str;
        }

        #endregion
    }
}
