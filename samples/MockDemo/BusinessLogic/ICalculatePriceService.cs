using System;
using System.Collections.Generic;
using System.Text;

namespace BusinessLogic
{
    // The interface makes it possible to replace the real discount service with a mock in unit tests.
    public interface ICalculateDiscountService
    {
        public double CalculateDiscountPercent(double price);
    }
