using System;
using System.Collections.Generic;
using System.Text;

namespace BusinessLogic
{
    // Interfacet gør det muligt at udskifte den rigtige discount service med et mock i unit tests.
    public interface ICalculateDiscountService
    {
        public double CalculateDiscountProcent(double price);
    }
}
