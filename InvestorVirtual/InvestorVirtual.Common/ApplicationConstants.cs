namespace InvestorVirtual.GCommon;

public class ApplicationConstants
{
    public const int DefaultPageSize = 10;
    public const int StartingDay = 1;
    public const int MaxSimulationDays = 10;
    public const decimal StartingBalance = 10000m;
    public const string PricePerShareColumnType = "DECIMAL(6, 2)";
    public const string DefaultDecimalColumnType = "DECIMAL(18, 2)";
    public const string SharesDecimalColumnType = "DECIMAL(18, 8)";
    public const string DefaultStartingBalanceType = "DECIMAL(7, 2)";
    public const string DateFormat = "dd-MM-yyyy";
    public const string DefaultUserRole = "User";
    public const string AdministratorRole = "Administrator";
}