using System;
using UnityEngine;

namespace Nukebox.Games.Facility.GaneshaTemple.Offerings
{
    [System.Serializable]
    public class OfferingData
    {
        public string offeringId;
        public string offeringName;
        public int requiredDivinityLevel;
        public string skuId;
        public bool isIAPOnly;
    }
}
