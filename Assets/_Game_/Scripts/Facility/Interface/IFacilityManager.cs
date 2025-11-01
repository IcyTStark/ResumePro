public interface IFacilityManager
{
    void RegisterFacility(FacilityTypes type, IFacility facility);
    IFacility GetFacility(FacilityTypes type);
}