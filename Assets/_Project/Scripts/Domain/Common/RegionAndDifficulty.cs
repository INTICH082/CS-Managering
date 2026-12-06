using System;

namespace CSManager.Domain.Common
{
    public enum EsportsRegion
    {
        Europe = 0,
        CIS = 1,
        NorthAmerica = 2,
        SouthAmerica = 3,
        Asia = 4,
        Oceania = 5
    }

    public enum StartDifficulty
    {
        Grassroots = 0,     // Amateur start, tight budget, low reputation
        Challenger = 1,     // Semi-pro tier 2/3 backing
        ProContender = 2,   // Solid org with good sponsors
        TycoonInvestor = 3  // High budget investor backing
    }

    public sealed class BrandColors
    {
        public string PrimaryHex { get; set; } = "#F59E0B";
        public string SecondaryHex { get; set; } = "#161B22";
        public string AccentHex { get; set; } = "#F0F6FC";

        public BrandColors()
        {
        }

        public BrandColors(string primaryHex, string secondaryHex, string accentHex)
        {
            PrimaryHex = primaryHex;
            SecondaryHex = secondaryHex;
            AccentHex = accentHex;
        }

        public BrandColors Clone()
        {
            return new BrandColors(PrimaryHex, SecondaryHex, AccentHex);
        }
    }
}
