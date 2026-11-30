namespace MpftClinicSpace.Web.Domain;

/// <summary>
/// The role a user holds in the application. Stored as a string in the database
/// so the data is readable and adding a role does not depend on numeric ordering.
/// </summary>
public enum UserRole
{
    Requester = 0,
    Administrator = 1
}
