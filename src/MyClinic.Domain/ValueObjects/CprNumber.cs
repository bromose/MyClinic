using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;

namespace MyClinic.Domain.ValueObjects
{
    public record CprNumber
    {
        public string CprNumberAsString { get; init; }
        public DateOnly BirthDate { get; init; }

        public int Age { get => CalculateAge(); }

        public CprNumber(string cpr)
        {
            if (string.IsNullOrWhiteSpace(cpr) || cpr.Length != 11)
                throw new ArgumentException("Invalid CPR number");

            CprNumberAsString = cpr;

            var dag = int.Parse(cpr.Substring(0, 2));
            var maaned = int.Parse(cpr.Substring(2, 2));
            var aarToCifre = int.Parse(cpr.Substring(4, 2));
            var checkDigit = int.Parse(cpr.Substring(7, 1));

            var yearFourDigits = 0;

            // Logic for determining the century from the 7th digit
            switch (checkDigit)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                    yearFourDigits = 1900 + aarToCifre;
                    break;
                case 4:
                case 9:
                    yearFourDigits = aarToCifre <= 36 ? 2000 + aarToCifre : 1900 + aarToCifre;
                    break;
                case 5:
                case 6:
                case 7:
                case 8:
                    yearFourDigits = aarToCifre <= 57 ? 2000 + aarToCifre : 1800 + aarToCifre;
                    break;
            }

            var birthDate = new DateTime(yearFourDigits, maaned, dag);
            BirthDate = DateOnly.FromDateTime(birthDate);
        }

        private int CalculateAge()
        {
            var nu = DateTime.Today;
            var age = nu.Year - BirthDate.Year;

            // If the birthday has not yet occurred this year, subtract one year
            if (BirthDate > DateOnly.FromDateTime(nu.AddYears(-age)))
                age--;

            return age;
        }


    }
}
