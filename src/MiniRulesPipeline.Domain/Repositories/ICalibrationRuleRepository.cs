using MiniRulesPipeline.Domain.Entities;

namespace MiniRulesPipeline.Domain.Repositories;

public interface ICalibrationRuleRepository
{
    IReadOnlyList<CalibrationRule> GetAll();
}
