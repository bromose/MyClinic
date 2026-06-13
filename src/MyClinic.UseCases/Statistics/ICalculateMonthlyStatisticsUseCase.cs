using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Statistics;

public interface ICalculateMonthlyStatisticsUseCase
{
    Task<MonthlyStatisticsDto> Execute(int year, int month);
}