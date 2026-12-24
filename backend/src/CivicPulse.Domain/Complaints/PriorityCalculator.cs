using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Complaints;

/// <summary>Derived issue priority at read time (TRD 18.3, BR-PRI-01 to 04). Never stored.</summary>
public static class PriorityCalculator
{
    public static Priority For(int reporterCount, ComplaintStatus status)
    {
        if (status == ComplaintStatus.Closed)
        {
            return Priority.Low;
        }

        if (reporterCount >= 5)
        {
            return Priority.High;
        }

        if (reporterCount >= 2)
        {
            return Priority.Medium;
        }

        return Priority.Low;
    }
}
