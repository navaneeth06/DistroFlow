namespace DistroFlow.Application.DTOs.Employees;

public class InviteEmployeeResponse
{
    public EmployeeResponse Employee { get; set; } = new();

    // False if the employee was added but the email failed; the Administrator can resend it.
    public bool InviteEmailSent { get; set; }
}
