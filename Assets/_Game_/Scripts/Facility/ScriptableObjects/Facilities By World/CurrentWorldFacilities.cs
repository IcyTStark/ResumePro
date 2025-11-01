using System.Collections.Generic;
using UnityEngine;

using TypeReferences;

[CreateAssetMenu(fileName = "CurrentWorldFacilities", menuName = "ScriptableObjects/Facility/CurrentWorldFacilities")]
public class CurrentWorldFacilities : ScriptableObject
{
    [SerializeField] private List<Facility> facilities;

    public List<Facility> Facilities => facilities;
}