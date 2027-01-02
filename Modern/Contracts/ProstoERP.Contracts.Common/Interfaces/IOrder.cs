namespace ProstoERP.Contracts.Common.Interfaces;

public interface IOrder
{
    public string SerialNumber { get; set; }

    public long? ProcessInstanceId { get; set; }
}
