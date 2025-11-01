using System;
using Newtonsoft.Json;

[System.Serializable]
public class AnalyticsData
{
    [JsonProperty]
    public string firstLaunchDate;
    [JsonProperty]
    public string lastPlayedDate;

    [JsonProperty]
    public bool isGameEnded;

    [JsonProperty]
    public int daysSinceInstall;
    [JsonProperty]
    public int daysPlayed;
    [JsonProperty]
    internal float playerLTV;
    [JsonProperty]
    public double lifetimeAdRevenue;

    [JsonProperty]
    public int totalAdsPlayed;
    [JsonProperty]
    public int totalAartiPerformed;
    [JsonProperty]
    public int totalBhajanPerformed;
    [JsonProperty]
    public int totalVIPDarshan;
    [JsonProperty]
    public int totalTempleVisits;
    [JsonProperty]
    public int totalDevoteesServed;

    public void UpdateAnalyticsData()
    {
        DateTime today = DateTime.UtcNow.Date;
        DateTime firstLaunchDate;

        if (string.IsNullOrEmpty(this.firstLaunchDate))
        {
            this.firstLaunchDate = today.ToString("yyyy-MM-dd");
            firstLaunchDate = today;
        }
        else
        {
            firstLaunchDate = DateTime.Parse(this.firstLaunchDate);
        }

        daysSinceInstall = (today - firstLaunchDate).Days + 1;

        DateTime lastPlayedDate;
        if (!string.IsNullOrEmpty(this.lastPlayedDate))
        {
            lastPlayedDate = DateTime.Parse(this.lastPlayedDate);
        }
        else
        {
            lastPlayedDate = today.AddDays(-1); 
        }

        if (today > lastPlayedDate)
        {
            daysPlayed += 1;
        }

        this.lastPlayedDate = today.ToString("yyyy-MM-dd");
    }
}