using System.Collections.Generic;

namespace CSManager.Domain.MatchEngine
{
    public static partial class MapGraphCatalog
    {
        private static void AddClassicMaps(Dictionary<string, MapGraph> dict)
        {
            // 7. DE_OVERPASS — Steep Terrain Drop: High Overpass A (+0.75) & Fountain (+0.80) down to Water Canal (-0.85) & Lower B (-0.75)
            dict["de_overpass"] = CreateMap("de_overpass", "Overpass", 0.54f,
                new List<MapFloorShape>
                {
                    Elevated(0.38f, 0.08f, 0.18f, 0.13f, 0.45f),
                    TSpawnFloor(0.40f, 0.10f, 0.14f, 0.09f, 0.45f),
                    Elevated(0.18f, 0.24f, 0.20f, 0.22f, 0.80f, tag: "+2F FOUNTAIN"),// Playground / Fountain ridge
                    Elevated(0.14f, 0.46f, 0.14f, 0.30f, 0.65f, tag: "A LONG"),      // Long A Ridge
                    Elevated(0.30f, 0.48f, 0.16f, 0.22f, 0.55f, tag: "TOILETS"),     // Toilets / Party
                    SiteAFloor(0.28f, 0.72f, 0.20f, 0.19f, 0.75f),                   // Upper A Overpass Deck (+0.75)
                    CtSpawnFloor(0.48f, 0.79f, 0.15f, 0.13f, 0.40f),                 // Bank / CT Spawn
                    Floor(0.43f, 0.38f, 0.12f, 0.22f, 0.10f),                        // Connector Stairs
                    Water(0.54f, 0.28f, 0.18f, 0.24f, -0.85f, tag: "-2F CANAL"),     // Deep Water Canal!
                    Underpass(0.70f, 0.24f, 0.14f, 0.26f, -0.80f, tag: "-2F MONSTER"),// Monster Tunnel under Bridge!
                    Depressed(0.58f, 0.48f, 0.16f, 0.18f, -0.65f, tag: "-1F SHORT"), // Short B / Pillar
                    SiteBFloor(0.64f, 0.66f, 0.21f, 0.18f, -0.75f),                  // Lower B Bombsite Basin!
                    Elevated(0.56f, 0.78f, 0.15f, 0.12f, 0.70f, tag: "+2F HEAVEN")   // High Heaven Overpass above B!
                },
                new List<MapRampShape>
                {
                    Ramp(0.43f, 0.18f, 0.32f, 0.28f, 0.045f, 0.45f, 0.80f, MapRampKind.Stairs), // T -> Playground climb
                    Ramp(0.42f, 0.52f, 0.52f, 0.42f, 0.045f, 0.55f, -0.65f, MapRampKind.Stairs),// Connector stairs steep drop
                    Ramp(0.46f, 0.20f, 0.58f, 0.28f, 0.048f, 0.45f, -0.85f, MapRampKind.Slope), // T Yard down to Canal
                    Ramp(0.50f, 0.82f, 0.60f, 0.80f, 0.038f, 0.40f, 0.70f, MapRampKind.Slope),  // CT -> Heaven Bridge
                    Ramp(0.65f, 0.78f, 0.70f, 0.72f, 0.036f, 0.70f, -0.75f, MapRampKind.Drop)   // Heaven -> B Site drop
                },
                new List<MapPropShape>
                {
                    Prop(0.26f, 0.34f, 0.040f, 0.040f, MapPropKind.Pillar, 0.55f, 0.80f), // Fountain stone
                    Prop(0.34f, 0.80f, 0.048f, 0.025f, MapPropKind.Vehicle, 0.7f, 0.75f), // A Site Armored Truck
                    Prop(0.41f, 0.76f, 0.035f, 0.035f, MapPropKind.Box, 0.65f, 0.75f),    // Dice / Bank Box
                    Prop(0.73f, 0.71f, 0.042f, 0.042f, MapPropKind.Pillar, 0.90f, -0.75f),// B Site Concrete Pillar
                    Prop(0.66f, 0.72f, 0.030f, 0.030f, MapPropKind.Box, 0.60f, -0.75f)    // Toxic / Barrels
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.46f, 0.14f, 0.45f, 0.05f, 0.4f, "playground", "canal", "t_bridge"),
                Z("t_bridge", "T Tunnel Yard", MapZoneKind.ApproachB, 0.64f, 0.20f, -0.35f, 0.05f, 0.4f, "t_spawn", "canal", "monster"),
                Z("playground", "Playground / Fountain", MapZoneKind.Mid, 0.28f, 0.34f, 0.80f, 0.06f, 0.7f, "t_spawn", "long_a", "toilets"),
                Z("long_a", "Long A", MapZoneKind.ApproachA, 0.20f, 0.60f, 0.65f, 0.06f, 0.85f, "playground", "toilets", "site_a"),
                Z("toilets", "Toilets / Party", MapZoneKind.Mid, 0.35f, 0.58f, 0.55f, 0.07f, 0.7f, "playground", "long_a", "conn", "site_a"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.36f, 0.82f, 0.75f, 0.12f, 0.65f, "long_a", "toilets", "ct_spawn"),
                Z("ct_spawn", "Bank / CT Spawn", MapZoneKind.CTSpawn, 0.52f, 0.84f, 0.40f, 0.09f, 0.55f, "site_a", "heaven_b", "site_b"),
                Z("conn", "Connector Stairs", MapZoneKind.Connector, 0.48f, 0.46f, 0.0f, 0.07f, 0.5f, "toilets", "short_b", "canal"),
                Z("canal", "Water / Canal", MapZoneKind.ApproachB, 0.60f, 0.36f, -0.85f, 0.04f, 0.4f, "t_spawn", "t_bridge", "conn", "short_b", "monster"),
                Z("monster", "Monster Tunnel", MapZoneKind.ApproachB, 0.77f, 0.44f, -0.80f, 0.05f, 0.35f, "t_bridge", "canal", "site_b"),
                Z("short_b", "Short B / Pillar", MapZoneKind.ApproachB, 0.65f, 0.56f, -0.65f, 0.07f, 0.5f, "conn", "canal", "site_b"),
                Z("site_b", "B Site (Lower)", MapZoneKind.SiteB, 0.74f, 0.72f, -0.75f, 0.13f, 0.5f, "monster", "short_b", "heaven_b", "ct_spawn"),
                Z("heaven_b", "Heaven B", MapZoneKind.Connector, 0.62f, 0.82f, 0.70f, 0.14f, 0.8f, "ct_spawn", "site_b"));

            // 8. DE_VERTIGO — Skyscraper 50F (-0.70) & 51F (+0.75) connected by Steep A Ramp, B Stairs & Mid Elevator
            dict["de_vertigo"] = CreateMap("de_vertigo", "Vertigo", 0.50f,
                new List<MapFloorShape>
                {
                    Depressed(0.12f, 0.10f, 0.24f, 0.20f, -0.70f, tag: "50F T SPAWN"),
                    TSpawnFloor(0.14f, 0.12f, 0.16f, 0.14f, -0.70f),
                    Depressed(0.36f, 0.12f, 0.38f, 0.16f, -0.65f, tag: "50F RAMP BASE"), // Lower 50F T Hallway
                    Depressed(0.14f, 0.30f, 0.14f, 0.24f, -0.55f, tag: "50F B STAIRS"), // B Stairs bottom
                    Floor(0.66f, 0.24f, 0.16f, 0.34f, 0.0f),                            // A Ramp climb
                    Elevated(0.80f, 0.42f, 0.09f, 0.26f, 0.55f, tag: "SCAFFOLD"),       // Outside Steel Scaffold!
                    Floor(0.36f, 0.38f, 0.24f, 0.24f, 0.20f),                           // Mid level
                    Elevated(0.62f, 0.60f, 0.26f, 0.26f, 0.75f, tag: "51F"),            // Upper 51F A Wing
                    SiteAFloor(0.68f, 0.64f, 0.17f, 0.18f, 0.75f),
                    Elevated(0.40f, 0.62f, 0.22f, 0.26f, 0.70f, tag: "51F"),            // Upper 51F Elevator/CT
                    CtSpawnFloor(0.45f, 0.79f, 0.18f, 0.12f, 0.70f),
                    Elevated(0.16f, 0.58f, 0.24f, 0.28f, 0.75f, tag: "51F"),            // Upper 51F B Wing
                    SiteBFloor(0.18f, 0.68f, 0.18f, 0.17f, 0.75f)
                },
                new List<MapRampShape>
                {
                    Ramp(0.73f, 0.22f, 0.75f, 0.58f, 0.060f, -0.65f, 0.75f, MapRampKind.Slope), // Iconic Steep A Ramp
                    Ramp(0.20f, 0.36f, 0.21f, 0.62f, 0.050f, -0.60f, 0.75f, MapRampKind.Stairs),// B Stairs 50F -> 51F
                    Ramp(0.44f, 0.24f, 0.48f, 0.48f, 0.050f, -0.65f, 0.20f, MapRampKind.Slope), // T Mid slope up
                    Ramp(0.50f, 0.56f, 0.54f, 0.66f, 0.045f, 0.20f, 0.70f, MapRampKind.Stairs)  // Mid -> Elevator steps
                },
                new List<MapPropShape>
                {
                    Prop(0.75f, 0.72f, 0.040f, 0.034f, MapPropKind.Box, 0.75f, 0.75f), // A Site Steel/Wood Boxes
                    Prop(0.84f, 0.76f, 0.036f, 0.030f, MapPropKind.Pillar, 0.90f, 0.75f),// Crane Counterweight
                    Prop(0.25f, 0.76f, 0.038f, 0.034f, MapPropKind.Box, 0.70f, 0.75f), // B Default Stacks
                    Prop(0.32f, 0.78f, 0.030f, 0.030f, MapPropKind.Box, 0.80f, 0.75f), // Electric Box
                    Prop(0.49f, 0.52f, 0.032f, 0.025f, MapPropKind.Box, 0.60f, 0.20f)  // Mid Sandbags
                },
                Z("t_spawn", "T Spawn (50F)", MapZoneKind.TSpawn, 0.21f, 0.18f, -0.70f, 0.05f, 0.3f, "t_mid", "b_stairs", "ramp_bot"),
                Z("ramp_bot", "Bottom Ramp (50F)", MapZoneKind.ApproachA, 0.66f, 0.20f, -0.65f, 0.06f, 0.4f, "t_spawn", "a_ramp"),
                Z("a_ramp", "A Ramp", MapZoneKind.ApproachA, 0.74f, 0.42f, 0.10f, 0.05f, 0.55f, "ramp_bot", "scaffold", "site_a"),
                Z("scaffold", "Scaffold", MapZoneKind.ApproachA, 0.84f, 0.56f, 0.55f, 0.06f, 0.6f, "a_ramp", "site_a"),
                Z("site_a", "A Site (51F)", MapZoneKind.SiteA, 0.76f, 0.74f, 0.75f, 0.12f, 0.55f, "a_ramp", "scaffold", "sidewalk", "elevator"),
                Z("sidewalk", "Sidewalk / Crane", MapZoneKind.SiteA, 0.84f, 0.82f, 0.75f, 0.11f, 0.5f, "site_a", "ct_spawn"),
                Z("t_mid", "Lower Mid (50F)", MapZoneKind.Mid, 0.46f, 0.34f, -0.25f, 0.05f, 0.4f, "t_spawn", "mid", "b_stairs"),
                Z("mid", "Mid Boost", MapZoneKind.Mid, 0.48f, 0.56f, 0.20f, 0.06f, 0.65f, "t_mid", "elevator", "electric", "a_ramp"),
                Z("elevator", "Elevator", MapZoneKind.Connector, 0.58f, 0.68f, 0.70f, 0.09f, 0.55f, "mid", "site_a", "ct_spawn"),
                Z("ct_spawn", "CT Spawn (51F)", MapZoneKind.CTSpawn, 0.54f, 0.84f, 0.70f, 0.08f, 0.4f, "sidewalk", "elevator", "electric", "site_b"),
                Z("b_stairs", "B Stairs (50F->51F)", MapZoneKind.ApproachB, 0.20f, 0.48f, -0.10f, 0.06f, 0.4f, "t_spawn", "t_mid", "site_b"),
                Z("site_b", "B Site (51F)", MapZoneKind.SiteB, 0.26f, 0.76f, 0.75f, 0.12f, 0.5f, "b_stairs", "electric", "ct_spawn"),
                Z("electric", "Electric / Headshot", MapZoneKind.Connector, 0.37f, 0.78f, 0.75f, 0.10f, 0.6f, "mid", "site_b", "ct_spawn"));

            // 9. DE_TRAIN — Sunken Rail Pits (-0.55), Popdog Ladder (+0.50 -> -0.30), High Heaven (+0.85), Train Tops (+0.55)
            dict["de_train"] = CreateMap("de_train", "Train", 0.55f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.08f, 0.14f, 0.15f, 0.20f, 0.20f),
                    Floor(0.22f, 0.18f, 0.38f, 0.13f, 0.25f),                        // Ivy Alley
                    Elevated(0.56f, 0.18f, 0.18f, 0.15f, 0.45f, tag: "IVY RIDGE"),   // Upper Ivy look
                    Floor(0.20f, 0.36f, 0.24f, 0.16f, 0.05f),                        // T Main approach
                    Elevated(0.36f, 0.50f, 0.14f, 0.18f, 0.45f, tag: "POPDOG TOP"),  // Popdog Ladder top
                    Depressed(0.46f, 0.32f, 0.34f, 0.28f, -0.15f),                   // A Rail Yard sunken pit
                    SiteAFloor(0.54f, 0.38f, 0.22f, 0.18f, 0.0f),                    // A Site
                    Elevated(0.50f, 0.28f, 0.10f, 0.09f, 0.85f, tag: "+2F HEAVEN"),  // Heaven A sniper tower!
                    Floor(0.76f, 0.28f, 0.14f, 0.20f, 0.20f),                        // Old Bomb / Olof
                    Floor(0.64f, 0.54f, 0.12f, 0.16f, 0.0f),                         // Z Connector
                    Elevated(0.18f, 0.62f, 0.24f, 0.18f, 0.55f, tag: "+1F B HALLS"), // Upper Brown Halls
                    Depressed(0.42f, 0.68f, 0.36f, 0.22f, -0.55f, tag: "-1F LOWER B"),// Sunken B Tracks Pit!
                    SiteBFloor(0.52f, 0.71f, 0.22f, 0.16f, -0.55f),                  // B Site sunken pit
                    Elevated(0.44f, 0.84f, 0.30f, 0.08f, 0.45f, tag: "+1F UPPER B"), // Upper B Balcony ledge
                    CtSpawnFloor(0.80f, 0.62f, 0.14f, 0.20f, 0.0f)                   // CT Spawn
                },
                new List<MapRampShape>
                {
                    Ramp(0.40f, 0.54f, 0.46f, 0.50f, 0.036f, 0.50f, -0.25f, MapRampKind.Ladder), // Popdog Ladder drop!
                    Ramp(0.36f, 0.72f, 0.48f, 0.74f, 0.048f, 0.55f, -0.55f, MapRampKind.Slope),  // B Ramp down to Lower B
                    Ramp(0.54f, 0.38f, 0.54f, 0.31f, 0.034f, 0.00f, 0.85f, MapRampKind.Ladder),  // Ladder to Heaven A
                    Ramp(0.74f, 0.78f, 0.66f, 0.84f, 0.038f, 0.00f, 0.45f, MapRampKind.Stairs)   // CT Upper B stairs
                },
                new List<MapPropShape>
                {
                    Prop(0.58f, 0.44f, 0.11f, 0.028f, MapPropKind.TrainCar, 0.75f, 0.0f), // Red/Green A Train
                    Prop(0.60f, 0.38f, 0.11f, 0.028f, MapPropKind.TrainCar, 0.75f, 0.0f), // Six Train
                    Prop(0.55f, 0.77f, 0.12f, 0.028f, MapPropKind.TrainCar, 0.75f, -0.55f),// B Site Bomb Train
                    Prop(0.58f, 0.70f, 0.10f, 0.028f, MapPropKind.TrainCar, 0.75f, -0.55f),// Oil Train
                    Prop(0.74f, 0.44f, 0.036f, 0.036f, MapPropKind.Box, 0.70f, 0.0f)      // E-Box
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.15f, 0.24f, 0.20f, 0.05f, 0.4f, "t_main", "ivy", "b_halls"),
                Z("ivy", "Ivy", MapZoneKind.Mid, 0.54f, 0.22f, 0.45f, 0.06f, 0.85f, "t_spawn", "olof", "site_a"),
                Z("t_main", "T Main", MapZoneKind.ApproachA, 0.36f, 0.44f, 0.05f, 0.05f, 0.75f, "t_spawn", "popdog", "site_a"),
                Z("popdog", "Popdog / Ladder", MapZoneKind.Connector, 0.42f, 0.56f, 0.15f, 0.06f, 0.4f, "t_main", "site_a", "b_halls"),
                Z("site_a", "A Site (Trains)", MapZoneKind.SiteA, 0.62f, 0.44f, 0.0f, 0.12f, 0.90f, "t_main", "ivy", "popdog", "heaven_a", "olof", "z_conn"),
                Z("heaven_a", "Heaven A", MapZoneKind.SiteA, 0.54f, 0.31f, 0.85f, 0.14f, 0.92f, "site_a"),
                Z("olof", "Old Bomb / Olof", MapZoneKind.Connector, 0.80f, 0.35f, 0.20f, 0.08f, 0.65f, "ivy", "site_a", "ct_spawn"),
                Z("z_conn", "Z Connector", MapZoneKind.Connector, 0.68f, 0.60f, 0.0f, 0.08f, 0.75f, "site_a", "site_b", "ct_spawn"),
                Z("b_halls", "Brown Halls (Upper)", MapZoneKind.ApproachB, 0.30f, 0.71f, 0.55f, 0.07f, 0.6f, "t_spawn", "popdog", "site_b", "upper_b"),
                Z("site_b", "B Site (Lower Tracks)", MapZoneKind.SiteB, 0.60f, 0.76f, -0.55f, 0.13f, 0.75f, "b_halls", "upper_b", "z_conn", "ct_spawn"),
                Z("upper_b", "Upper B Balcony", MapZoneKind.ApproachB, 0.56f, 0.87f, 0.45f, 0.09f, 0.7f, "b_halls", "site_b", "ct_spawn"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.86f, 0.72f, 0.0f, 0.08f, 0.5f, "olof", "z_conn", "site_b", "upper_b"));

            // 10. DE_CACHE — Classic T Left, CT Right, Vents (-0.50), Mid Boost (+0.65), Double Heaven (+0.80)
            dict["de_cache"] = CreateMap("de_cache", "Cache", 0.51f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.07f, 0.40f, 0.14f, 0.22f, 0.0f),
                    Floor(0.22f, 0.42f, 0.28f, 0.16f, 0.0f),                         // T Mid / Garage
                    Elevated(0.46f, 0.54f, 0.08f, 0.08f, 0.65f, tag: "BOOST"),       // Mid Boost perch!
                    Floor(0.50f, 0.42f, 0.18f, 0.16f, 0.10f),                        // Mid / Sandbags
                    Underpass(0.54f, 0.28f, 0.08f, 0.14f, -0.50f, tag: "-1F VENTS"), // Vents underpass
                    Floor(0.22f, 0.66f, 0.30f, 0.18f, 0.05f),                        // A Main / Squeaky hall
                    SiteAFloor(0.64f, 0.66f, 0.22f, 0.20f, 0.25f),                   // A Site
                    Elevated(0.80f, 0.80f, 0.12f, 0.10f, 0.80f, tag: "+1F HEAVEN A"),// Heaven / Catwalk A
                    Floor(0.22f, 0.16f, 0.28f, 0.18f, 0.0f),                         // B Main / Sun Room
                    Depressed(0.50f, 0.14f, 0.16f, 0.16f, -0.35f, tag: "CHECKERS"),  // Lower Checkers
                    SiteBFloor(0.66f, 0.14f, 0.20f, 0.20f, 0.0f),                    // B Site
                    Elevated(0.79f, 0.11f, 0.12f, 0.10f, 0.80f, tag: "+1F HEAVEN B"),// Heaven B
                    Floor(0.64f, 0.42f, 0.16f, 0.24f, 0.15f),                        // Highway / Tree
                    CtSpawnFloor(0.82f, 0.40f, 0.13f, 0.22f, 0.0f)                   // CT Spawn
                },
                new List<MapRampShape>
                {
                    Ramp(0.56f, 0.42f, 0.57f, 0.28f, 0.036f, 0.10f, -0.50f, MapRampKind.Drop),  // Vents Mid -> Checkers
                    Ramp(0.76f, 0.72f, 0.83f, 0.82f, 0.036f, 0.25f, 0.80f, MapRampKind.Ladder), // Quad -> Heaven A
                    Ramp(0.82f, 0.30f, 0.83f, 0.18f, 0.038f, 0.00f, 0.80f, MapRampKind.Stairs)  // CT -> Heaven B stairs
                },
                new List<MapPropShape>
                {
                    Prop(0.72f, 0.76f, 0.036f, 0.036f, MapPropKind.Box, 0.80f, 0.25f), // Red A Box
                    Prop(0.66f, 0.80f, 0.045f, 0.026f, MapPropKind.Vehicle, 0.7f, 0.25f),// Forklift
                    Prop(0.76f, 0.24f, 0.038f, 0.038f, MapPropKind.Box, 0.70f, 0.0f),  // B Center Crate
                    Prop(0.46f, 0.48f, 0.030f, 0.030f, MapPropKind.Box, 0.65f, 0.0f)   // Mid White Box
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.14f, 0.50f, 0.0f, 0.05f, 0.4f, "app_a", "mid", "app_b"),
                Z("mid", "Mid Garage", MapZoneKind.Mid, 0.46f, 0.50f, 0.10f, 0.05f, 0.85f, "t_spawn", "highway", "vents", "app_a", "app_b"),
                Z("vents", "Vents", MapZoneKind.Connector, 0.56f, 0.36f, -0.50f, 0.06f, 0.3f, "mid", "checkers"),
                Z("highway", "Highway / Z", MapZoneKind.Connector, 0.68f, 0.54f, 0.15f, 0.07f, 0.7f, "mid", "site_a", "ct_spawn"),
                Z("app_a", "A Main / Squeaky", MapZoneKind.ApproachA, 0.44f, 0.76f, 0.05f, 0.06f, 0.6f, "t_spawn", "mid", "site_a"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.73f, 0.76f, 0.25f, 0.11f, 0.5f, "app_a", "highway", "heaven_a", "ct_spawn"),
                Z("heaven_a", "Heaven A", MapZoneKind.SiteA, 0.85f, 0.84f, 0.80f, 0.13f, 0.75f, "site_a", "ct_spawn"),
                Z("app_b", "B Main / Halls", MapZoneKind.ApproachB, 0.38f, 0.22f, 0.0f, 0.05f, 0.5f, "t_spawn", "mid", "checkers", "site_b"),
                Z("checkers", "Checkers", MapZoneKind.ApproachB, 0.56f, 0.22f, -0.35f, 0.08f, 0.4f, "app_b", "vents", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.74f, 0.24f, 0.0f, 0.12f, 0.5f, "app_b", "checkers", "heaven_b", "ct_spawn"),
                Z("heaven_b", "Heaven B", MapZoneKind.SiteB, 0.84f, 0.15f, 0.80f, 0.13f, 0.75f, "site_b", "ct_spawn"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.88f, 0.50f, 0.0f, 0.08f, 0.5f, "highway", "site_a", "heaven_a", "site_b", "heaven_b"));

            // 11. DE_COBBLESTONE — Castle Battlements, Sniper Keep (+0.90), One-way Skyfall Drop (+0.80 -> -0.60), Sunken Courtyard (-0.30)
            dict["de_cobblestone"] = CreateMap("de_cobblestone", "Cobblestone", 0.49f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.08f, 0.14f, 0.15f, 0.18f, 0.0f),
                    Elevated(0.20f, 0.42f, 0.14f, 0.26f, 0.80f, tag: "+2F SKYFALL"), // Upper Dropper Room!
                    Depressed(0.30f, 0.56f, 0.12f, 0.14f, -0.60f, tag: "DROP PIT"),   // Drop Room Basin below!
                    Elevated(0.32f, 0.70f, 0.20f, 0.14f, 0.40f, tag: "+1F B PLAT"),   // Raised B Plat / Long B
                    SiteBFloor(0.42f, 0.74f, 0.22f, 0.18f, 0.15f),                    // B Site Statue
                    Depressed(0.34f, 0.34f, 0.22f, 0.20f, -0.30f, tag: "COURTYARD"),  // Sunken Courtyard
                    Elevated(0.56f, 0.54f, 0.12f, 0.14f, 0.90f, tag: "+2F TOWER"),    // Sniper Tower Keep
                    Floor(0.50f, 0.20f, 0.26f, 0.16f, 0.0f),                          // Long A Approach
                    Elevated(0.72f, 0.26f, 0.12f, 0.16f, 0.60f, tag: "BALCONY"),      // Balcony / Coop
                    SiteAFloor(0.74f, 0.40f, 0.18f, 0.20f, 0.25f),                    // A Site
                    CtSpawnFloor(0.74f, 0.72f, 0.18f, 0.18f, 0.0f)                    // CT Spawn Castle
                },
                new List<MapRampShape>
                {
                    Ramp(0.28f, 0.50f, 0.34f, 0.58f, 0.042f, 0.80f, -0.60f, MapRampKind.Drop),   // Iconic Dropper jump!
                    Ramp(0.36f, 0.62f, 0.42f, 0.74f, 0.046f, -0.60f, 0.15f, MapRampKind.Stairs), // Drop -> B Site stairs
                    Ramp(0.58f, 0.48f, 0.60f, 0.58f, 0.036f, 0.00f, 0.90f, MapRampKind.Stairs),  // Spiral Tower stairs
                    Ramp(0.68f, 0.30f, 0.78f, 0.42f, 0.046f, 0.00f, 0.25f, MapRampKind.Slope)    // Long A slope
                },
                new List<MapPropShape>
                {
                    Prop(0.50f, 0.82f, 0.042f, 0.042f, MapPropKind.Pillar, 0.9f, 0.15f), // B Broken Statue
                    Prop(0.82f, 0.48f, 0.036f, 0.036f, MapPropKind.Pillar, 0.8f, 0.25f), // A Site Gazebo Pillar
                    Prop(0.44f, 0.44f, 0.036f, 0.024f, MapPropKind.Box, 0.6f, -0.30f)    // Courtyard Fountain/Cart
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.14f, 0.22f, 0.0f, 0.05f, 0.4f, "mid", "skyfall", "long_a"),
                Z("skyfall", "Skyfall (Upper)", MapZoneKind.ApproachB, 0.26f, 0.52f, 0.80f, 0.06f, 0.3f, "t_spawn", "drop_pit"),
                Z("drop_pit", "Drop Pit", MapZoneKind.ApproachB, 0.34f, 0.62f, -0.60f, 0.08f, 0.3f, "skyfall", "b_plat", "site_b"),
                Z("b_plat", "B Plat / Broken", MapZoneKind.ApproachB, 0.38f, 0.76f, 0.40f, 0.06f, 0.7f, "drop_pit", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.50f, 0.82f, 0.15f, 0.12f, 0.5f, "b_plat", "drop_pit", "tower", "ct_spawn"),
                Z("mid", "Mid Courtyard", MapZoneKind.Mid, 0.44f, 0.44f, -0.30f, 0.05f, 0.7f, "t_spawn", "long_a", "tower", "site_b"),
                Z("tower", "Sniper Tower", MapZoneKind.Connector, 0.60f, 0.60f, 0.90f, 0.13f, 0.9f, "mid", "site_b", "site_a", "ct_spawn"),
                Z("long_a", "Long A", MapZoneKind.ApproachA, 0.64f, 0.28f, 0.0f, 0.06f, 0.8f, "t_spawn", "mid", "balcony", "site_a"),
                Z("balcony", "A Balcony / Coop", MapZoneKind.ApproachA, 0.78f, 0.34f, 0.60f, 0.08f, 0.6f, "long_a", "site_a"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.82f, 0.48f, 0.25f, 0.11f, 0.6f, "long_a", "balcony", "tower", "ct_spawn"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.82f, 0.80f, 0.0f, 0.08f, 0.5f, "site_b", "tower", "site_a"));
        }
    }
}
