using System;
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Kesco.Lib.Log;

namespace Kesco.Lib.Web.ConvertExtention
{
    public class Convert
    {
        protected const string strValTrue = "1";
        protected const string strValFalse = "0";

        public static Regex regex4KeysCollection = new Regex("[A-ZА-Я0-9_]+", RegexOptions.IgnoreCase);
        public static Regex regex4IntCollection = new Regex("-?\\d+", RegexOptions.IgnoreCase);
        public static Regex regex4DefaultCollection = new Regex("-?\\d+|@[a-z0-9]+|[_а-я0-9]+", RegexOptions.IgnoreCase);

        private static readonly NumberFormatInfo sqlLiteralDecimalFormat;

        static Convert()
        {
            sqlLiteralDecimalFormat = (NumberFormatInfo) NumberFormatInfo.InvariantInfo.Clone();
            sqlLiteralDecimalFormat.NumberDecimalSeparator = ".";
            sqlLiteralDecimalFormat.NumberGroupSeparator = "";
        }

        /// <summary>
        /// Преобразование версии библиотеки к int
        /// </summary>
        /// <param name="version">Номер версии</param>
        /// <returns></returns>
        public static int VersionToInt(Version version)
        {
            int versionInteger = int.Parse(version.Major.ToString().PadRight(5, '0'))
                                + int.Parse(version.Minor.ToString().PadRight(5, '0'))
                                + int.Parse(version.Build.ToString().PadRight(5, '0'))
                                + version.Revision;

            return versionInteger;
        }

        /// <summary>
        /// Формат преобразования чисел к строковому представлению, приемлемому в SQL операторах
        /// </summary>
        public static NumberFormatInfo SqlLiteralDecimalFormat
        {
            get { return (NumberFormatInfo) sqlLiteralDecimalFormat.Clone(); }
        }


        public static object ConvertFromString64(string data)
        {
            var formatter = new BinaryFormatter();
            var stream = new MemoryStream(System.Convert.FromBase64String(data));
            return formatter.Deserialize(stream);
        }

        public static string ConvertToString64(object data)
        {
            var stream = new MemoryStream();
            var formatter = new BinaryFormatter();
            string rez = "";

            try
            {
                formatter.Serialize(stream, data);
                rez = System.Convert.ToBase64String(stream.ToArray());
            }
            finally
            {
                stream.Close();
            }

            return rez;
        }


        public static string NameValueCollection2Str(NameValueCollection col)
        {
            return NameValueCollection2Str(col, ";", ";");
        }

        public static string NameValueCollection2Str(NameValueCollection col, string separatorItems,
                                                     string separatorPair)
        {
            var b = new StringBuilder();
            int i = 0;
            foreach (string key in col.Keys)
            {
                if (i > 0) b.Append(separatorItems);
                b.Append(key);
                b.Append(separatorPair);
                b.Append(col[key]);
                i++;
            }
            return b.ToString();
        }


        public static string Collection2Str(StringCollection col)
        {
            var b = new StringBuilder();
            for (int i = 0; i < col.Count; i++)
            {
                if (i > 0) b.Append(",");
                b.Append(col[i]);
            }
            return b.ToString();
        }

        public static StringCollection Str2Collection(string val)
        {
            return Str2Collection(val, regex4DefaultCollection);
        }

        public static StringCollection Str2Collection(string val, Regex regex)
        {
            var col = new StringCollection();
            MatchCollection m = regex.Matches(val);

            for (int i = 0; i < m.Count; i++) col.Add(m[i].Value.Trim());
            return col;
        }


        public static string ArrayList2Str(ArrayList col)
        {
            var b = new StringBuilder();
            for (int i = 0; i < col.Count; i++)
            {
                if (i > 0) b.Append(",");
                b.Append(col[i]);
            }
            return b.ToString();
        }


        private static string Decimal2Str(decimal val)
        {
            return Decimal2Str(val, 0);
        }

        public static string Decimal2Str(decimal val, int scale)
        {
            if (scale < 0) scale = 0;

            string maxScaleDecimal = val.ToString("", sqlLiteralDecimalFormat);
            string userScaleDecimal = val.ToString((scale > 0 ? "N" + scale.ToString() : ""), sqlLiteralDecimalFormat);

            return DecimalStr2Str(maxScaleDecimal.Length > userScaleDecimal.Length ? maxScaleDecimal : userScaleDecimal);
        }

        private static string DecimalStr2Str(string s)
        {
            Match m = Regex.Match(s, "[.]\\d*(0+)$", RegexOptions.RightToLeft);
            if (m.Success) s = s.Remove(m.Groups[1].Index, m.Groups[1].Length);
            m = Regex.Match(s, "[.]$");
            if (m.Success) s = s.Remove(m.Index, 1);
            m = Regex.Match(s, "^-?(0+)\\d+");
            if (m.Success) s = s.Remove(m.Groups[1].Index, m.Groups[1].Length);
            return s;
        }


        public static decimal Str2Decimal(string val, decimal defaultValue)
        {
            if (val == null || val.Length == 0) return defaultValue;
            return Str2Decimal(val);
        }

        public static decimal Str2Decimal(string val)
        {
            string cultureInfo = String.Format(
                @"Thread.CurrentThread.CurrentCulture = {0},
Thread.CurrentThread.CurrentUICulture = {1},
NumberFormatInfo.CurrentInfo.NumberDecimalSeparator = {2},
NumberFormatInfo.CurrentInfo.NumberGroupSeparator = {3},
NumberFormatInfo.InvariantInfo.NumberDecimalSeparator = {4},
NumberFormatInfo.InvariantInfo.NumberGroupSeparator = {5}",
                Thread.CurrentThread.CurrentCulture.Name,
                Thread.CurrentThread.CurrentUICulture.Name,
                NumberFormatInfo.CurrentInfo.NumberDecimalSeparator,
                NumberFormatInfo.CurrentInfo.NumberGroupSeparator,
                NumberFormatInfo.InvariantInfo.NumberDecimalSeparator,
                NumberFormatInfo.InvariantInfo.NumberGroupSeparator
                );

//			if( System.Threading.Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName.ToLower() != "ru" )
//				Kesco.Lib.Log.Logger.WriteEx( new Kesco.Lib.Log.LogicalException( "Проверка культурных настроек", cultureInfo, System.Reflection.Assembly.GetExecutingAssembly().GetName(), Kesco.Lib.Log.Priority.Info ) );

            try
            {
                val = val.Replace(NumberFormatInfo.CurrentInfo.NumberGroupSeparator, " ");
                val = val.Replace(NumberFormatInfo.CurrentInfo.NumberDecimalSeparator, ".");

                var nfi = (NumberFormatInfo) NumberFormatInfo.InvariantInfo.Clone();
                nfi.NumberDecimalSeparator = ".";
                nfi.NumberGroupSeparator = " ";

                Double dbl;
                if (Double.TryParse(val, NumberStyles.Any, nfi, out dbl))
                    return (Decimal) dbl;
                else
                {
                    nfi = (NumberFormatInfo) NumberFormatInfo.CurrentInfo.Clone();
                    nfi.NumberDecimalSeparator = ".";
                    return System.Convert.ToDecimal(val.Replace(" ", ""), nfi);
                }
            }
            catch (Exception)
            {
                throw new LogicalException("Невозможно преобразовать строку '" + val + "' к типу Decimal", cultureInfo,
                                           Assembly.GetExecutingAssembly().GetName());
            }
        }


        private static string Double2Str(double val)
        {
            return Double2Str(val, 0);
        }

        public static string Double2Str(double val, int scale)
        {
            if (scale < 0) scale = 0;

            string maxScaleDouble = val.ToString("", sqlLiteralDecimalFormat);
            string userScaleDouble = val.ToString((scale > 0 ? "N" + scale.ToString() : ""), sqlLiteralDecimalFormat);

            return DecimalStr2Str(maxScaleDouble.Length > userScaleDouble.Length ? maxScaleDouble : userScaleDouble);
        }

        public static double Str2Double(string val, double defaultValue)
        {
            if (val == null || val.Length == 0) return defaultValue;
            return Str2Double(val);
        }

        public static double Str2Double(string val)
        {
            return double.Parse(val.Replace(".", NumberFormatInfo.CurrentInfo.NumberDecimalSeparator));
        }


        public static string DateTime2Str(DateTime val)
        {
            return Regex.Replace(val.ToString("yyyyMMddHHmmss"), "000000$", "");
        }

        public static DateTime Str2DateTime(string val, DateTime defaultValue)
        {
            if (val == null || val.Length == 0) return defaultValue;
            return Str2DateTime(val);
        }

        public static DateTime Str2DateTime(string val)
        {
            if (val.IndexOf(":") > 0 && val.Length == 8)
                return DateTime.Parse(DateTime.MinValue.ToString("yyyy.MM.dd") + " " + val);

            return DateTime.ParseExact(val.PadRight(14, '0'), "yyyyMMddHHmmss",
                                       CultureInfo.InvariantCulture);
        }


        public static string Time2Str(DateTime val)
        {
            return val.ToString("HH:mm:ss");
        }

        public static DateTime Str2Time(string val)
        {
            return DateTime.ParseExact(val.PadRight(6, '0'), "HHmmss",
                                       CultureInfo.InvariantCulture);
        }


        public static string Bool2Str(bool val)
        {
            return val ? strValTrue : strValFalse;
        }

        public static bool Str2Bool(string val, bool defaultValue)
        {
            if (val == null || val.Length == 0) return defaultValue;
            return Str2Bool(val);
        }

        public static bool Str2Bool(string val)
        {
            return val.Equals(strValTrue);
        }


        public static string Object2Str(object val)
        {
            if (val is bool) return Bool2Str((bool) val);
            else if (val is decimal) return Decimal2Str((decimal) val);
            else if (val is double || val is float) return Double2Str((double) val);
            else if (val is DateTime) return DateTime2Str((DateTime) val);
            else if (val is StringCollection) return Collection2Str((StringCollection) val);
            else return val.ToString();
        }


        public static object GetMaxValue(params object[] args)
        {
            object maxVal = args[0];
            for (int i = 1; i < args.Length; i++)
                if (Comparer.Default.Compare(args[i], maxVal) > 0)
                    maxVal = args[i];
            return maxVal;
        }

        #region Округление

        public static float Round(float numToRound, int numOfDec)
        {
            return (float) Round((decimal) numToRound, numOfDec);
        }


        public static double Round(double numToRound, int numOfDec)
        {
            return (double) Round((decimal) numToRound, numOfDec);
        }


        public static decimal Round(decimal numToRound, int numOfDec)
        {
            if (numOfDec < 0)
                throw new ArgumentException("Число десятичных знаков должно быть больше или равно 0");

            return decimal.Parse(numToRound.ToString("N" + numOfDec));
        }

        #endregion
    }
}