// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("z2d9NoqazfCWsP/TiObmY5/+S/94E1aqfy7tvFeNkBeFN/UsHaAOgJLrVFWFMNIV2KkDhMZtIujR2Spri9mKliPHunnUqPCpCyVY6jycSo6jssj//nZvfjS8aCpjPtbXcEuLi+dsOS/eOfWWtnABUdDjClRd9V3RCRSJhlFniTClg+EqCiHeov9wSa68asAcD6TE5ZdEq24HyKrEqMdDn8d19tXH+vH+3XG/cQD69vb28vf0jnnR1lV3P4ydTrPh80imm3k17Tvduk8ztasaEogMIY5GWjODGOEVEPqh75ySFpobNiqPW6znGslGj4mhRx3ATszK4WWpiTUWDpnt7QxQIvt19vj3x3X2/fV19vb3Kt/a83z4/5Rs6lGsDmVaePX09vf2");
        private static int[] order = new int[] { 4,2,13,3,10,8,7,12,10,11,10,11,12,13,14 };
        private static int key = 247;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
