using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Readers;
using System;
using System.Collections.Generic;
using System.Text;

namespace MyClinic.UseCases.Statistics
{
    internal class CalculateMonthlyStatisticsUseCase
    {
        private readonly IConsultationReader _reader;
        public CalculateMonthlyStatisticsUseCase(IConsultationReader reader) => _reader = reader;

        public async Task<MonthlyStatisticsDto> Execute(int year, int month)
        {
            // Fetch raw data with async (I/O-bound)
            var consultations = await _reader.GetForMonthAsync(year, month);

            // Calculate in parallel (CPU-bound)
            var totalScore = await Task.Run(() =>
            {
                decimal total = 0;
                Lock gate = new();

                Parallel.For(
                    fromInclusive: 0,
                    toExclusive: consultations.Count,
                    localInit: () => 0m,
                    body: (i, state, local) =>
                        local + CalculateComplexityScore(consultations[i]),
                    localFinally: local =>
                    {
                        lock (gate) total += local;
                    });

                return total;
            });

            return new MonthlyStatisticsDto(year, month, consultations.Count, totalScore);
        }

        private decimal CalculateComplexityScore(ConsultationDto k)
        {
             /* ... */
             return 1;
        }
  