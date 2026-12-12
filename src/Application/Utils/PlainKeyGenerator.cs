namespace InterportCargo.Application.Utils;
                                                                                                                                                                               
public sealed class PlainEmployeeKeyGenerator : IEmployeeKeyGenerator                                     
{                                                                                                                                                                            
    public string Encode(int employeeId, string email) => $"{employeeId}_{email}";                        
}
