using UnityEngine;

public interface IFacility
{
    int Level { get; }

    void SpawnUnlockedFacility(Vector3 position, FacilityDirections facilityDirections, int facilityInstanceCount);
    void UpgradeFacility();
    void GenerateRevenue();

    void UpgradeCapacity();
    void UpgradeServeTime();
    void UpgradeVolunteers();
    void UpgradeSpecialItem();
}