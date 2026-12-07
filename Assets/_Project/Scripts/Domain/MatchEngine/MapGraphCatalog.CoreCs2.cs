using System.Collections.Generic;

namespace CSManager.Domain.MatchEngine
{
    public static partial class MapGraphCatalog
    {
        private static void AddCoreCs2Maps(Dictionary<string, MapGraph> dict)
        {
            // 1. DE_MIRAGE — Classic A bottom, B top-left, Mid center, T right, Underpass (-0.75) & Window (+0.80) & Palace (+0.75)
            dict["de_mirage"] = CreateMap("de_mirage", "Mirage", 0.52f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.83f, 0.28f, 0.12f, 0.16f, 0.05f),
                    Floor(0.74f, 0.22f, 0.10f, 0.12f, 0.10f),                      // T Approach / Slope
                    Floor(0.60f, 0.20f, 0.16f, 0.11f, 0.15f),                      // A Ramp
                    Elevated(0.56f, 0.08f, 0.22f, 0.10f, 0.75f, tag: "+2F PALACE"),// Palace upper balcony
                    SiteAFloor(0.41f, 0.14f, 0.20f, 0.18f, 0.0f),                  // A Site
                    Elevated(0.36f, 0.11f, 0.07f, 0.06f, 0.35f, tag: "TICKET"),    // Ticket Booth ledge
                    CtSpawnFloor(0.20f, 0.11f, 0.16f, 0.16f, 0.0f),                // CT Spawn
                    Floor(0.33f, 0.26f, 0.11f, 0.16f, 0.20f),                      // Jungle
                    Floor(0.43f, 0.30f, 0.08f, 0.16f, 0.35f),                      // Connector
                    Floor(0.67f, 0.42f, 0.17f, 0.17f, 0.10f),                      // Top Mid
                    Floor(0.47f, 0.44f, 0.21f, 0.14f, 0.0f),                       // Mid
                    Underpass(0.40f, 0.39f, 0.18f, 0.07f, -0.75f, tag: "-1F UNDERPASS"), // Underpass depressed tunnel!
                    Elevated(0.29f, 0.43f, 0.10f, 0.12f, 0.80f, tag: "+1F NEST"),  // Window / Sniper's Nest
                    Floor(0.32f, 0.56f, 0.09f, 0.12f, 0.40f),                      // Ladder Room
                    Elevated(0.40f, 0.60f, 0.23f, 0.09f, 0.25f),                   // Catwalk / Short B
                    Floor(0.26f, 0.64f, 0.16f, 0.08f, 0.25f),                      // Arches
                    Floor(0.18f, 0.48f, 0.11f, 0.24f, 0.0f),                       // Market / Kitchen
                    Floor(0.16f, 0.26f, 0.12f, 0.24f, 0.0f),                       // CT -> Market hall
                    SiteBFloor(0.16f, 0.72f, 0.18f, 0.17f, 0.20f),                 // B Site
                    Elevated(0.34f, 0.76f, 0.44f, 0.10f, 0.60f, tag: "+1F APTS"),  // B Apartments 2nd floor
                    Floor(0.75f, 0.44f, 0.11f, 0.36f, 0.20f)                       // T Back Alley to Apts
                },
                new List<MapRampShape>
                {
                    Ramp(0.76f, 0.28f, 0.66f, 0.25f, 0.045f, 0.05f, 0.15f, MapRampKind.Slope),  // T to A Ramp
                    Ramp(0.77f, 0.24f, 0.74f, 0.14f, 0.040f, 0.10f, 0.75f, MapRampKind.Stairs), // T Stairs to Palace
                    Ramp(0.58f, 0.14f, 0.54f, 0.20f, 0.045f, 0.75f, 0.00f, MapRampKind.Drop),   // Palace drop onto A
                    Ramp(0.47f, 0.31f, 0.47f, 0.43f, 0.045f, 0.15f, 0.40f, MapRampKind.Stairs), // Connector stairs
                    Ramp(0.56f, 0.44f, 0.46f, 0.43f, 0.042f, 0.00f, -0.75f, MapRampKind.Stairs),// Mid stairs down to Underpass
                    Ramp(0.42f, 0.43f, 0.43f, 0.60f, 0.036f, -0.75f, 0.25f, MapRampKind.Stairs),// Underpass stairs up to B Short
                    Ramp(0.35f, 0.56f, 0.34f, 0.51f, 0.030f, 0.40f, 0.80f, MapRampKind.Ladder), // Ladder room to Nest
                    Ramp(0.41f, 0.79f, 0.32f, 0.80f, 0.042f, 0.60f, 0.20f, MapRampKind.Drop)    // B Apts Balcony drop
                },
                new List<MapPropShape>
                {
                    Prop(0.47f, 0.21f, 0.035f, 0.035f, MapPropKind.Box, 0.6f, 0f),     // Default A boxes
                    Prop(0.52f, 0.26f, 0.032f, 0.032f, MapPropKind.Box, 0.6f, 0f),     // Triple box
                    Prop(0.42f, 0.24f, 0.028f, 0.028f, MapPropKind.Box, 0.5f, 0f),     // Firebox
                    Prop(0.57f, 0.26f, 0.038f, 0.030f, MapPropKind.Box, 0.85f, 0f),    // Stairs/Tetris stack
                    Prop(0.39f, 0.15f, 0.035f, 0.045f, MapPropKind.Building, 0.9f, 0.3f), // Ticket booth
                    Prop(0.59f, 0.50f, 0.035f, 0.035f, MapPropKind.Box, 0.55f, 0f),    // Mid top boxes
                    Prop(0.24f, 0.78f, 0.045f, 0.025f, MapPropKind.Vehicle, 0.7f, 0.2f),// B Van
                    Prop(0.20f, 0.84f, 0.025f, 0.025f, MapPropKind.Pillar, 0.85f, 0.2f),// Bench/Pillar
                    Prop(0.28f, 0.74f, 0.025f, 0.032f, MapPropKind.Box, 0.6f, 0.2f),   // B Default box
                    Prop(0.22f, 0.58f, 0.040f, 0.022f, MapPropKind.Box, 0.5f, 0f)      // Market counter
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.89f, 0.36f, 0.05f, 0.05f, 0.3f, "t_slope", "top_mid", "t_apts"),
                Z("t_slope", "T Slope", MapZoneKind.ApproachA, 0.78f, 0.27f, 0.10f, 0.05f, 0.4f, "t_spawn", "a_ramp", "palace"),
                Z("a_ramp", "A Ramp", MapZoneKind.ApproachA, 0.67f, 0.25f, 0.15f, 0.06f, 0.5f, "t_slope", "site_a"),
                Z("palace", "Palace", MapZoneKind.ApproachA, 0.67f, 0.13f, 0.75f, 0.08f, 0.6f, "t_slope", "site_a"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.50f, 0.22f, 0.0f, 0.12f, 0.6f, "a_ramp", "palace", "conn", "jungle", "ticket"),
                Z("ticket", "Ticket Booth", MapZoneKind.Connector, 0.39f, 0.16f, 0.30f, 0.11f, 0.7f, "site_a", "ct_spawn", "jungle"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.26f, 0.18f, 0.0f, 0.08f, 0.5f, "ticket", "jungle", "market_hall"),
                Z("jungle", "Jungle", MapZoneKind.Connector, 0.37f, 0.33f, 0.20f, 0.10f, 0.7f, "site_a", "ticket", "ct_spawn", "conn", "window"),
                Z("conn", "Connector", MapZoneKind.Connector, 0.47f, 0.36f, 0.35f, 0.09f, 0.6f, "site_a", "jungle", "mid", "underpass"),
                Z("top_mid", "Top Mid", MapZoneKind.Mid, 0.73f, 0.50f, 0.10f, 0.05f, 0.8f, "t_spawn", "mid", "t_apts"),
                Z("mid", "Mid", MapZoneKind.Mid, 0.56f, 0.50f, 0.0f, 0.03f, 0.9f, "top_mid", "conn", "short", "underpass", "window"),
                Z("underpass", "Underpass", MapZoneKind.Mid, 0.45f, 0.43f, -0.75f, 0.05f, 0.3f, "mid", "conn", "short"),
                Z("window", "Window", MapZoneKind.Mid, 0.33f, 0.48f, 0.80f, 0.13f, 0.95f, "jungle", "mid", "ladder"),
                Z("ladder", "Ladder Room", MapZoneKind.Connector, 0.36f, 0.60f, 0.40f, 0.07f, 0.4f, "window", "short"),
                Z("short", "Catwalk / Short", MapZoneKind.Connector, 0.46f, 0.64f, 0.25f, 0.06f, 0.6f, "mid", "underpass", "ladder", "b_arches"),
                Z("b_arches", "B Short Arches", MapZoneKind.ApproachB, 0.33f, 0.68f, 0.25f, 0.07f, 0.5f, "short", "site_b", "market"),
                Z("market_hall", "Market Hall", MapZoneKind.Connector, 0.20f, 0.36f, 0.0f, 0.07f, 0.4f, "ct_spawn", "market"),
                Z("market", "Kitchen / Market", MapZoneKind.Connector, 0.22f, 0.58f, 0.0f, 0.09f, 0.6f, "market_hall", "b_arches", "site_b"),
                Z("t_apts", "T Apartments", MapZoneKind.ApproachB, 0.74f, 0.78f, 0.55f, 0.05f, 0.3f, "t_spawn", "top_mid", "b_apts"),
                Z("b_apts", "B Apartments", MapZoneKind.ApproachB, 0.48f, 0.80f, 0.60f, 0.06f, 0.4f, "t_apts", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.24f, 0.78f, 0.20f, 0.12f, 0.5f, "b_apts", "b_arches", "market"));

            // 2. DE_DUST2 — Iconic T Spawn (+0.55), Suicide (-0.50), Pit (-0.85), A Site Plateau (+0.65), CT Mid (-0.35), Lower Tun (-0.45)
            dict["de_dust2"] = CreateMap("de_dust2", "Dust II", 0.49f,
                new List<MapFloorShape>
                {
                    Elevated(0.34f, 0.07f, 0.26f, 0.11f, 0.55f, tag: "+1F T SPAWN"),// T Spawn plateau
                    TSpawnFloor(0.36f, 0.08f, 0.16f, 0.08f, 0.55f),
                    Floor(0.14f, 0.12f, 0.22f, 0.14f, 0.25f),                       // Outside Long / Tunnels West
                    Floor(0.60f, 0.14f, 0.16f, 0.13f, 0.15f),                       // Outside Long East
                    Depressed(0.45f, 0.20f, 0.07f, 0.22f, -0.50f, tag: "-1F SUICIDE"), // Suicide trench!
                    Floor(0.42f, 0.42f, 0.16f, 0.22f, -0.15f),                      // Mid
                    Floor(0.62f, 0.23f, 0.12f, 0.11f, 0.0f),                        // Long Doors
                    Floor(0.74f, 0.28f, 0.16f, 0.34f, -0.15f),                      // A Long lane
                    Depressed(0.84f, 0.36f, 0.11f, 0.22f, -0.85f, tag: "-2F PIT"),  // Pit deep depression!
                    Floor(0.76f, 0.62f, 0.16f, 0.14f, 0.15f),                       // A Car / Long slope
                    Elevated(0.72f, 0.75f, 0.19f, 0.18f, 0.65f),                    // A Site high plateau
                    SiteAFloor(0.74f, 0.77f, 0.16f, 0.14f, 0.65f),
                    Elevated(0.55f, 0.45f, 0.11f, 0.20f, 0.45f, tag: "+1F CAT"),   // Catwalk / Xbox top
                    Elevated(0.62f, 0.64f, 0.13f, 0.12f, 0.65f, tag: "SHORT A"),    // Short A
                    Depressed(0.49f, 0.64f, 0.17f, 0.24f, -0.35f, tag: "-1F CT MID"),// CT Mid under Short
                    CtSpawnFloor(0.54f, 0.83f, 0.16f, 0.11f, -0.25f),               // CT Spawn
                    Floor(0.28f, 0.78f, 0.22f, 0.12f, 0.0f),                        // B Doors -> CT Mid
                    Floor(0.14f, 0.26f, 0.14f, 0.26f, 0.10f),                       // B Upper Tunnels
                    Depressed(0.28f, 0.42f, 0.14f, 0.15f, -0.45f, tag: "LOWER TUN"),// Lower B Tunnels
                    SiteBFloor(0.12f, 0.70f, 0.19f, 0.22f, 0.05f),                  // B Site
                    Elevated(0.12f, 0.86f, 0.11f, 0.07f, 0.40f, tag: "+1F B PLAT")  // B Platform
                },
                new List<MapRampShape>
                {
                    Ramp(0.46f, 0.18f, 0.48f, 0.25f, 0.045f, 0.55f, -0.50f, MapRampKind.Slope), // T Spawn -> Suicide
                    Ramp(0.84f, 0.54f, 0.88f, 0.44f, 0.050f, 0.00f, -0.85f, MapRampKind.Slope), // Long -> Pit
                    Ramp(0.82f, 0.62f, 0.82f, 0.76f, 0.055f, -0.10f, 0.65f, MapRampKind.Slope), // A Long ramp up to A Site
                    Ramp(0.54f, 0.53f, 0.60f, 0.62f, 0.045f, 0.10f, 0.65f, MapRampKind.Stairs), // Mid -> Cat/Short stairs
                    Ramp(0.22f, 0.48f, 0.30f, 0.48f, 0.040f, 0.10f, -0.45f, MapRampKind.Stairs),// Upper -> Lower Tunnels
                    Ramp(0.17f, 0.81f, 0.17f, 0.88f, 0.040f, 0.05f, 0.40f, MapRampKind.Stairs)  // B Site -> B Platform
                },
                new List<MapPropShape>
                {
                    Prop(0.47f, 0.58f, 0.032f, 0.032f, MapPropKind.Box, 0.75f, -0.15f), // Xbox
                    Prop(0.44f, 0.63f, 0.045f, 0.015f, MapPropKind.WallDivider, 0.9f, -0.25f), // Mid Double Doors
                    Prop(0.80f, 0.81f, 0.035f, 0.035f, MapPropKind.Box, 0.65f, 0.65f),  // A Default Boxes
                    Prop(0.84f, 0.69f, 0.045f, 0.026f, MapPropKind.Vehicle, 0.6f, 0.15f),// Long Car
                    Prop(0.70f, 0.33f, 0.038f, 0.018f, MapPropKind.Box, 0.8f, 0.0f),    // Blue Container Long
                    Prop(0.17f, 0.78f, 0.035f, 0.035f, MapPropKind.Box, 0.65f, 0.05f),  // B Double Stack
                    Prop(0.24f, 0.73f, 0.042f, 0.024f, MapPropKind.Vehicle, 0.6f, 0.05f),// B Car
                    Prop(0.62f, 0.82f, 0.042f, 0.025f, MapPropKind.Box, 0.6f, -0.25f)   // CT Cross boxes
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.46f, 0.12f, 0.55f, 0.06f, 0.7f, "suicide", "outside_tuns", "outside_long"),
                Z("suicide", "Suicide", MapZoneKind.Mid, 0.48f, 0.28f, -0.50f, 0.01f, 0.85f, "t_spawn", "mid", "lower_tuns"),
                Z("outside_tuns", "Outside Tunnels", MapZoneKind.ApproachB, 0.22f, 0.18f, 0.20f, 0.05f, 0.3f, "t_spawn", "upper_tuns"),
                Z("outside_long", "Outside Long", MapZoneKind.ApproachA, 0.64f, 0.18f, 0.15f, 0.04f, 0.4f, "t_spawn", "long_doors"),
                Z("long_doors", "Long Doors", MapZoneKind.ApproachA, 0.67f, 0.28f, 0.0f, 0.07f, 0.5f, "outside_long", "a_long"),
                Z("a_long", "A Long", MapZoneKind.ApproachA, 0.80f, 0.42f, -0.15f, 0.04f, 0.85f, "long_doors", "pit", "a_ramp"),
                Z("pit", "Pit", MapZoneKind.ApproachA, 0.89f, 0.46f, -0.85f, 0.14f, 0.90f, "a_long"),
                Z("a_ramp", "A Ramp / Car", MapZoneKind.ApproachA, 0.82f, 0.67f, 0.20f, 0.07f, 0.7f, "a_long", "site_a", "ct_ramp"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.81f, 0.82f, 0.65f, 0.11f, 0.7f, "a_ramp", "goose", "short_a", "ct_ramp"),
                Z("goose", "Goose", MapZoneKind.SiteA, 0.87f, 0.89f, 0.68f, 0.10f, 0.6f, "site_a"),
                Z("short_a", "Short A", MapZoneKind.Connector, 0.68f, 0.69f, 0.65f, 0.07f, 0.6f, "catwalk", "site_a"),
                Z("catwalk", "Catwalk", MapZoneKind.Connector, 0.59f, 0.56f, 0.45f, 0.06f, 0.6f, "mid", "short_a"),
                Z("mid", "Top / X-Box Mid", MapZoneKind.Mid, 0.48f, 0.52f, -0.15f, 0.04f, 0.90f, "suicide", "catwalk", "mid_doors", "lower_tuns"),
                Z("mid_doors", "Mid Doors", MapZoneKind.Mid, 0.49f, 0.65f, -0.25f, 0.08f, 0.85f, "mid", "ct_mid"),
                Z("ct_mid", "CT Mid", MapZoneKind.Connector, 0.57f, 0.76f, -0.35f, 0.05f, 0.6f, "mid_doors", "ct_spawn", "b_doors"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.62f, 0.87f, -0.25f, 0.07f, 0.5f, "ct_mid", "ct_ramp"),
                Z("ct_ramp", "CT A Ramp", MapZoneKind.Connector, 0.72f, 0.78f, 0.20f, 0.05f, 0.5f, "ct_spawn", "site_a", "a_ramp"),
                Z("lower_tuns", "Lower Tunnels", MapZoneKind.Mid, 0.34f, 0.48f, -0.45f, 0.06f, 0.4f, "mid", "suicide", "upper_tuns"),
                Z("upper_tuns", "Upper B Tunnels", MapZoneKind.ApproachB, 0.20f, 0.44f, 0.10f, 0.06f, 0.3f, "outside_tuns", "lower_tuns", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.18f, 0.78f, 0.05f, 0.12f, 0.6f, "upper_tuns", "b_plat", "b_doors"),
                Z("b_plat", "B Platform", MapZoneKind.SiteB, 0.17f, 0.88f, 0.40f, 0.11f, 0.6f, "site_b"),
                Z("b_doors", "B Doors / Window", MapZoneKind.Connector, 0.33f, 0.82f, 0.0f, 0.09f, 0.7f, "site_b", "ct_mid"));

            // 3. DE_INFERNO — Sloping Banana (+0.35), Upper Apts (+0.80), Graveyard (+0.65), Pit (-0.70)
            dict["de_inferno"] = CreateMap("de_inferno", "Inferno", 0.51f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.08f, 0.18f, 0.13f, 0.18f, 0.0f),
                    Floor(0.20f, 0.26f, 0.14f, 0.14f, 0.15f),                       // T Ramp
                    Floor(0.30f, 0.12f, 0.26f, 0.12f, 0.0f),                        // Alt Mid / Mexico
                    Depressed(0.39f, 0.26f, 0.08f, 0.08f, -0.45f, tag: "UNDERPASS"),// Mexico underpass!
                    Floor(0.32f, 0.34f, 0.28f, 0.10f, 0.15f),                       // Mid
                    Floor(0.32f, 0.44f, 0.10f, 0.28f, 0.20f, angleDeg: -22f),       // Banana ascending slope
                    SiteBFloor(0.41f, 0.72f, 0.20f, 0.19f, 0.35f),                  // B Site
                    Floor(0.58f, 0.78f, 0.18f, 0.12f, 0.10f),                       // Ruins / Church
                    CtSpawnFloor(0.72f, 0.64f, 0.16f, 0.18f, 0.0f),                 // CT Spawn / Well
                    Floor(0.58f, 0.44f, 0.18f, 0.22f, 0.10f),                       // Arch / Long / Speedways
                    Floor(0.56f, 0.26f, 0.14f, 0.12f, 0.35f),                       // Boiler / Short
                    Elevated(0.52f, 0.10f, 0.26f, 0.11f, 0.80f, tag: "+1F APTS"),   // Apartments 2nd floor!
                    SiteAFloor(0.72f, 0.26f, 0.15f, 0.17f, 0.25f),                  // A Site
                    Depressed(0.86f, 0.24f, 0.09f, 0.16f, -0.70f, tag: "-1F PIT"),  // A Pit depression!
                    Elevated(0.84f, 0.10f, 0.11f, 0.14f, 0.65f, tag: "+1F GRAVEYARD"),// Graveyard high ledge!
                    Floor(0.81f, 0.44f, 0.11f, 0.18f, 0.05f)                        // Library / Moto
                },
                new List<MapRampShape>
                {
                    Ramp(0.18f, 0.26f, 0.28f, 0.34f, 0.045f, 0.00f, 0.20f, MapRampKind.Slope),   // T Ramp
                    Ramp(0.36f, 0.44f, 0.45f, 0.72f, 0.050f, 0.00f, 0.35f, MapRampKind.Slope),   // Banana climb
                    Ramp(0.51f, 0.20f, 0.56f, 0.16f, 0.038f, 0.00f, 0.80f, MapRampKind.Stairs),  // Stairs to Apts
                    Ramp(0.74f, 0.18f, 0.77f, 0.26f, 0.040f, 0.80f, 0.25f, MapRampKind.Drop),    // Balcony jump
                    Ramp(0.85f, 0.32f, 0.88f, 0.28f, 0.036f, 0.25f, -0.70f, MapRampKind.Slope),  // Pit drop
                    Ramp(0.86f, 0.22f, 0.88f, 0.18f, 0.035f, -0.70f, 0.65f, MapRampKind.Stairs)  // Pit -> Graveyard stairs
                },
                new List<MapPropShape>
                {
                    Prop(0.47f, 0.78f, 0.040f, 0.040f, MapPropKind.Pillar, 0.7f, 0.35f), // B Fountain
                    Prop(0.55f, 0.85f, 0.038f, 0.025f, MapPropKind.Box, 0.7f, 0.35f),    // B Coffins / First Box
                    Prop(0.41f, 0.84f, 0.035f, 0.025f, MapPropKind.Box, 0.65f, 0.35f),   // New Box
                    Prop(0.37f, 0.54f, 0.042f, 0.024f, MapPropKind.Vehicle, 0.6f, 0.15f),// Banana Car
                    Prop(0.78f, 0.33f, 0.034f, 0.034f, MapPropKind.Box, 0.65f, 0.25f),   // A Site Default
                    Prop(0.73f, 0.40f, 0.042f, 0.024f, MapPropKind.Vehicle, 0.6f, 0.25f),// Truck / Hay Cart
                    Prop(0.71f, 0.56f, 0.032f, 0.028f, MapPropKind.Box, 0.6f, 0.10f)     // Moto/Arch box
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.13f, 0.24f, 0.0f, 0.05f, 0.3f, "t_ramp", "alt_mid"),
                Z("t_ramp", "T Ramp", MapZoneKind.Mid, 0.26f, 0.33f, 0.15f, 0.04f, 0.4f, "t_spawn", "mid", "banana_bot"),
                Z("alt_mid", "Alt Mid", MapZoneKind.ApproachA, 0.36f, 0.18f, 0.0f, 0.05f, 0.4f, "t_spawn", "apts", "mid"),
                Z("banana_bot", "Bottom Banana", MapZoneKind.ApproachB, 0.35f, 0.50f, 0.10f, 0.05f, 0.6f, "t_ramp", "banana_top"),
                Z("banana_top", "Top Banana / Car", MapZoneKind.ApproachB, 0.42f, 0.66f, 0.28f, 0.07f, 0.7f, "banana_bot", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.49f, 0.80f, 0.35f, 0.13f, 0.6f, "banana_top", "ruins", "ct_b"),
                Z("ruins", "Ruins / Church", MapZoneKind.Connector, 0.64f, 0.83f, 0.10f, 0.09f, 0.5f, "site_b", "ct_spawn"),
                Z("ct_b", "Coffins / CT B", MapZoneKind.Connector, 0.57f, 0.74f, 0.25f, 0.10f, 0.6f, "site_b", "ct_spawn"),
                Z("mid", "Mid", MapZoneKind.Mid, 0.44f, 0.39f, 0.15f, 0.04f, 0.85f, "t_ramp", "alt_mid", "top_mid"),
                Z("top_mid", "Top Mid", MapZoneKind.Mid, 0.57f, 0.39f, 0.20f, 0.04f, 0.8f, "mid", "boiler", "arch"),
                Z("boiler", "Boiler / Short", MapZoneKind.ApproachA, 0.64f, 0.31f, 0.35f, 0.07f, 0.4f, "top_mid", "apts", "site_a"),
                Z("apts", "A Apartments", MapZoneKind.ApproachA, 0.62f, 0.15f, 0.80f, 0.07f, 0.4f, "alt_mid", "boiler", "balcony"),
                Z("balcony", "A Balcony", MapZoneKind.ApproachA, 0.75f, 0.18f, 0.80f, 0.08f, 0.5f, "apts", "site_a", "pit"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.78f, 0.34f, 0.25f, 0.11f, 0.5f, "boiler", "balcony", "pit", "arch", "library"),
                Z("pit", "A Pit", MapZoneKind.SiteA, 0.90f, 0.29f, -0.70f, 0.16f, 0.7f, "site_a", "balcony", "graveyard"),
                Z("graveyard", "Graveyard", MapZoneKind.SiteA, 0.89f, 0.16f, 0.65f, 0.14f, 0.8f, "pit"),
                Z("arch", "Long / Arch", MapZoneKind.Connector, 0.65f, 0.52f, 0.10f, 0.08f, 0.7f, "top_mid", "site_a", "library", "ct_spawn"),
                Z("library", "Library", MapZoneKind.Connector, 0.85f, 0.52f, 0.05f, 0.09f, 0.6f, "site_a", "arch", "ct_spawn"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.78f, 0.68f, 0.0f, 0.08f, 0.5f, "arch", "library", "ruins", "ct_b"));

            // 4. DE_NUKE — Two-Story Facility: Upper A (+0.15), Heaven (+0.85), Roof (+0.95) vs Lower B (-0.90) & Secret Tunnel
            dict["de_nuke"] = CreateMap("de_nuke", "Nuke", 0.56f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.08f, 0.42f, 0.14f, 0.18f, 0.0f),
                    Elevated(0.24f, 0.43f, 0.14f, 0.14f, 0.95f, tag: "+2F ROOF"),   // T Marshmallow / Roof
                    Floor(0.32f, 0.52f, 0.13f, 0.16f, 0.10f),                       // Lobby
                    Floor(0.45f, 0.58f, 0.08f, 0.12f, 0.10f),                       // Hut / Squeaky
                    SiteAFloor(0.51f, 0.50f, 0.16f, 0.20f, 0.15f),                  // Upper A Site
                    Elevated(0.62f, 0.68f, 0.14f, 0.10f, 0.85f, tag: "+1F HEAVEN"), // Heaven Upper
                    Floor(0.66f, 0.56f, 0.10f, 0.12f, 0.0f),                        // Hell (under Heaven)
                    CtSpawnFloor(0.80f, 0.46f, 0.14f, 0.18f, 0.0f),                 // CT Spawn
                    Floor(0.28f, 0.14f, 0.54f, 0.16f, 0.0f),                        // Outside / Yard
                    Floor(0.54f, 0.34f, 0.13f, 0.14f, -0.35f),                      // Ramp upper->mid
                    Underpass(0.40f, 0.24f, 0.34f, 0.24f, -0.90f, tag: "-1F LOWER"),// Subterranean Lower B Floor!
                    SiteBFloor(0.48f, 0.28f, 0.17f, 0.15f, -0.90f),                 // Lower B Bombsite (-0.90)
                    Underpass(0.65f, 0.24f, 0.12f, 0.12f, -0.85f, tag: "SECRET")    // Secret tunnel
                },
                new List<MapRampShape>
                {
                    Ramp(0.20f, 0.48f, 0.28f, 0.50f, 0.040f, 0.00f, 0.95f, MapRampKind.Ladder), // T Silo / Roof ladder
                    Ramp(0.66f, 0.60f, 0.68f, 0.70f, 0.036f, 0.00f, 0.85f, MapRampKind.Ladder), // Hell -> Heaven ladder
                    Ramp(0.58f, 0.48f, 0.58f, 0.35f, 0.052f, 0.15f, -0.90f, MapRampKind.Slope), // Big Ramp down to B
                    Ramp(0.52f, 0.52f, 0.52f, 0.41f, 0.035f, 0.15f, -0.90f, MapRampKind.Drop),  // Vents drop Upper->Lower
                    Ramp(0.72f, 0.18f, 0.70f, 0.28f, 0.040f, 0.00f, -0.85f, MapRampKind.Stairs) // Outside Secret stairs
                },
                new List<MapPropShape>
                {
                    Prop(0.56f, 0.57f, 0.042f, 0.042f, MapPropKind.Silo, 0.85f, 0.15f), // A Site Reactor Silo 1
                    Prop(0.62f, 0.55f, 0.035f, 0.035f, MapPropKind.Silo, 0.85f, 0.15f), // A Hut Roof / Silo 2
                    Prop(0.55f, 0.35f, 0.045f, 0.045f, MapPropKind.Silo, 0.80f, -0.90f),// B Site Core Reactor
                    Prop(0.46f, 0.20f, 0.065f, 0.032f, MapPropKind.Box, 0.85f, 0.0f),   // Red Box Outside
                    Prop(0.66f, 0.20f, 0.065f, 0.032f, MapPropKind.Building, 0.9f, 0.0f)// Garage Outside
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.14f, 0.50f, 0.0f, 0.05f, 0.4f, "lobby", "t_roof", "outside"),
                Z("t_roof", "T Roof / Marsh", MapZoneKind.ApproachA, 0.30f, 0.50f, 0.95f, 0.06f, 0.8f, "t_spawn", "lobby", "outside"),
                Z("lobby", "Lobby", MapZoneKind.ApproachA, 0.38f, 0.56f, 0.10f, 0.05f, 0.3f, "t_spawn", "t_roof", "hut", "ramp_top"),
                Z("hut", "Hut / Squeaky", MapZoneKind.ApproachA, 0.48f, 0.61f, 0.10f, 0.06f, 0.3f, "lobby", "site_a"),
                Z("site_a", "A Site (Upper)", MapZoneKind.SiteA, 0.58f, 0.58f, 0.15f, 0.14f, 0.4f, "hut", "heaven", "vents", "ramp_top"),
                Z("heaven", "Heaven", MapZoneKind.Connector, 0.67f, 0.72f, 0.85f, 0.13f, 0.75f, "site_a", "hell"),
                Z("hell", "Hell / Locker", MapZoneKind.Connector, 0.70f, 0.61f, 0.0f, 0.08f, 0.5f, "heaven", "ct_spawn", "ramp_top"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.86f, 0.54f, 0.0f, 0.07f, 0.5f, "hell", "outside"),
                Z("outside", "Outside / Yard", MapZoneKind.Mid, 0.52f, 0.20f, 0.0f, 0.04f, 0.92f, "t_spawn", "t_roof", "ct_spawn", "secret"),
                Z("ramp_top", "Ramp Room", MapZoneKind.ApproachB, 0.59f, 0.44f, -0.25f, 0.06f, 0.5f, "lobby", "site_a", "hell", "site_b"),
                Z("vents", "Vents (Drop)", MapZoneKind.Connector, 0.50f, 0.48f, -0.45f, 0.04f, 0.3f, "site_a", "site_b", "decon"),
                Z("secret", "Secret Stairs", MapZoneKind.ApproachB, 0.70f, 0.27f, -0.85f, 0.06f, 0.5f, "outside", "site_b"),
                Z("decon", "Decon / Control", MapZoneKind.Connector, 0.44f, 0.34f, -0.90f, 0.09f, 0.4f, "vents", "site_b"),
                Z("site_b", "B Site (Lower)", MapZoneKind.SiteB, 0.57f, 0.34f, -0.90f, 0.13f, 0.5f, "ramp_top", "vents", "secret", "decon"));

            // 5. DE_ANCIENT — Flooded Water (-0.60), Mid/Red Room (+0.45), Cave (+0.55), Pyramid A (+0.40)
            dict["de_ancient"] = CreateMap("de_ancient", "Ancient", 0.52f,
                new List<MapFloorShape>
                {
                    TSpawnFloor(0.42f, 0.08f, 0.16f, 0.11f, 0.0f),
                    Water(0.60f, 0.18f, 0.18f, 0.22f, -0.60f, tag: "-1F WATER"),   // Dark Water Channel!
                    Floor(0.42f, 0.22f, 0.16f, 0.20f, 0.10f),                       // Ruins / T Mid
                    Floor(0.43f, 0.42f, 0.15f, 0.18f, 0.05f),                       // Mid
                    Elevated(0.39f, 0.58f, 0.13f, 0.11f, 0.45f, tag: "RED ROOM"),   // Red Room / Elbow
                    Floor(0.16f, 0.20f, 0.18f, 0.36f, 0.0f),                        // A Main approach
                    SiteAFloor(0.14f, 0.64f, 0.20f, 0.20f, 0.40f),                  // A Site Pyramid
                    Floor(0.32f, 0.58f, 0.12f, 0.16f, 0.25f),                       // Donut
                    Floor(0.24f, 0.80f, 0.14f, 0.11f, 0.20f),                       // Temple
                    Floor(0.72f, 0.36f, 0.14f, 0.26f, 0.30f),                       // B Ramp / Lane
                    Elevated(0.58f, 0.50f, 0.14f, 0.14f, 0.55f, tag: "+1F CAVE"),   // Cave / Jaguar high
                    SiteBFloor(0.70f, 0.64f, 0.20f, 0.20f, 0.50f),                  // B Site Courtyard
                    CtSpawnFloor(0.44f, 0.80f, 0.18f, 0.12f, 0.05f)                 // CT Spawn
                },
                new List<MapRampShape>
                {
                    Ramp(0.56f, 0.14f, 0.64f, 0.26f, 0.042f, 0.00f, -0.60f, MapRampKind.Slope), // Down to Dark Water
                    Ramp(0.72f, 0.38f, 0.78f, 0.58f, 0.050f, -0.20f, 0.50f, MapRampKind.Slope), // B Ramp climb
                    Ramp(0.24f, 0.56f, 0.24f, 0.68f, 0.048f, 0.00f, 0.40f, MapRampKind.Stairs), // A Main steps up
                    Ramp(0.50f, 0.54f, 0.62f, 0.56f, 0.036f, 0.05f, 0.55f, MapRampKind.Stairs)  // Mid -> Cave steps
                },
                new List<MapPropShape>
                {
                    Prop(0.23f, 0.73f, 0.042f, 0.042f, MapPropKind.Pillar, 0.85f, 0.40f),// A Site Central Temple Block
                    Prop(0.79f, 0.72f, 0.038f, 0.038f, MapPropKind.Pillar, 0.90f, 0.50f),// B Site Big Pillar
                    Prop(0.74f, 0.78f, 0.030f, 0.030f, MapPropKind.Box, 0.60f, 0.50f),   // B Long Box
                    Prop(0.49f, 0.50f, 0.035f, 0.024f, MapPropKind.Box, 0.50f, 0.05f)    // Mid Cover Stone
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.50f, 0.14f, 0.0f, 0.05f, 0.3f, "ruins", "a_yard", "dark_water"),
                Z("a_yard", "T A Hall", MapZoneKind.ApproachA, 0.25f, 0.25f, 0.0f, 0.05f, 0.4f, "t_spawn", "app_a"),
                Z("app_a", "A Main", MapZoneKind.ApproachA, 0.23f, 0.46f, 0.10f, 0.06f, 0.6f, "a_yard", "site_a"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.23f, 0.74f, 0.40f, 0.12f, 0.5f, "app_a", "donut", "temple"),
                Z("donut", "Donut", MapZoneKind.Connector, 0.37f, 0.64f, 0.25f, 0.09f, 0.6f, "mid", "site_a", "red_room"),
                Z("temple", "Temple", MapZoneKind.Connector, 0.31f, 0.84f, 0.20f, 0.09f, 0.5f, "site_a", "ct_spawn"),
                Z("ruins", "T Mid Ruins", MapZoneKind.Mid, 0.50f, 0.30f, 0.10f, 0.05f, 0.5f, "t_spawn", "mid", "dark_water"),
                Z("mid", "Mid", MapZoneKind.Mid, 0.50f, 0.50f, 0.05f, 0.04f, 0.85f, "ruins", "red_room", "donut", "cave"),
                Z("red_room", "Red Room / House", MapZoneKind.Mid, 0.46f, 0.64f, 0.45f, 0.11f, 0.85f, "mid", "donut", "ct_spawn"),
                Z("dark_water", "Water / Jaguar", MapZoneKind.ApproachB, 0.68f, 0.28f, -0.60f, 0.06f, 0.4f, "t_spawn", "ruins", "app_b"),
                Z("app_b", "B Ramp", MapZoneKind.ApproachB, 0.78f, 0.46f, 0.30f, 0.05f, 0.6f, "dark_water", "cave", "site_b"),
                Z("cave", "Cave / Cheetah", MapZoneKind.Connector, 0.65f, 0.56f, 0.55f, 0.08f, 0.5f, "mid", "app_b", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.80f, 0.72f, 0.50f, 0.12f, 0.5f, "app_b", "cave", "ct_spawn"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.52f, 0.86f, 0.05f, 0.08f, 0.5f, "temple", "red_room", "site_b"));

            // 6. DE_ANUBIS — Sunken Canal (-0.85) running UNDER Elevated Mid Bridge (+0.55) & A Heaven (+0.75)
            dict["de_anubis"] = CreateMap("de_anubis", "Anubis", 0.47f,
                new List<MapFloorShape>
                {
                    Elevated(0.40f, 0.06f, 0.18f, 0.12f, 0.30f),
                    TSpawnFloor(0.42f, 0.08f, 0.14f, 0.09f, 0.30f),
                    Water(0.28f, 0.34f, 0.44f, 0.14f, -0.85f, tag: "-1F CANAL"),   // Deep Sunken Canal Waterway!
                    Water(0.58f, 0.24f, 0.14f, 0.16f, -0.80f, tag: "BOAT"),         // Boat Water Basin
                    Elevated(0.44f, 0.38f, 0.12f, 0.24f, 0.55f, tag: "+1F BRIDGE"), // Mid Stone Bridge OVER Canal!
                    Floor(0.14f, 0.28f, 0.14f, 0.32f, 0.05f),                       // B Main approach
                    Floor(0.28f, 0.52f, 0.14f, 0.14f, -0.35f),                      // E-Box / Connector stairs
                    SiteBFloor(0.13f, 0.62f, 0.19f, 0.20f, 0.0f),                   // B Site
                    Floor(0.20f, 0.78f, 0.16f, 0.12f, 0.20f),                       // Palace / Temple B
                    Floor(0.72f, 0.32f, 0.15f, 0.34f, 0.0f),                        // A Main
                    SiteAFloor(0.68f, 0.68f, 0.20f, 0.18f, 0.35f),                  // A Site Plateau
                    Elevated(0.79f, 0.79f, 0.13f, 0.12f, 0.75f, tag: "+1F HEAVEN"), // A Heaven
                    CtSpawnFloor(0.44f, 0.81f, 0.18f, 0.12f, 0.10f),                // CT Spawn
                    Floor(0.36f, 0.70f, 0.32f, 0.10f, 0.15f)                        // Camera / CT Rotates
                },
                new List<MapRampShape>
                {
                    Ramp(0.50f, 0.22f, 0.62f, 0.32f, 0.040f, 0.25f, -0.80f, MapRampKind.Drop),  // Drop into Boat Water
                    Ramp(0.36f, 0.44f, 0.34f, 0.56f, 0.042f, -0.85f, 0.00f, MapRampKind.Stairs),// Canal -> E-Box/B stairs
                    Ramp(0.77f, 0.62f, 0.77f, 0.72f, 0.048f, 0.00f, 0.35f, MapRampKind.Stairs), // A Main -> A Site steps
                    Ramp(0.74f, 0.78f, 0.82f, 0.84f, 0.036f, 0.35f, 0.75f, MapRampKind.Stairs)  // A -> Heaven stairs
                },
                new List<MapPropShape>
                {
                    Prop(0.21f, 0.70f, 0.038f, 0.038f, MapPropKind.Pillar, 0.8f, 0.0f),  // B Center Obelisk
                    Prop(0.76f, 0.75f, 0.038f, 0.034f, MapPropKind.Box, 0.7f, 0.35f),    // A Site Pillar/Box
                    Prop(0.64f, 0.35f, 0.045f, 0.022f, MapPropKind.Vehicle, 0.5f, -0.8f),// Canal Boat!
                    Prop(0.50f, 0.52f, 0.030f, 0.030f, MapPropKind.Box, 0.5f, 0.55f)     // Mid Bridge Block
                },
                Z("t_spawn", "T Spawn", MapZoneKind.TSpawn, 0.48f, 0.12f, 0.30f, 0.05f, 0.4f, "t_ruins", "app_b", "boat"),
                Z("t_ruins", "T Ruins", MapZoneKind.Mid, 0.48f, 0.28f, 0.25f, 0.05f, 0.5f, "t_spawn", "mid", "canal"),
                Z("mid", "Mid Bridge", MapZoneKind.Mid, 0.50f, 0.52f, 0.55f, 0.04f, 0.85f, "t_ruins", "mid_doors", "app_a"),
                Z("mid_doors", "Mid Doors / Temple", MapZoneKind.Connector, 0.50f, 0.70f, 0.20f, 0.08f, 0.7f, "mid", "ct_spawn", "site_a"),
                Z("boat", "Boat / Canal East", MapZoneKind.ApproachA, 0.65f, 0.34f, -0.80f, 0.06f, 0.4f, "t_spawn", "canal", "app_a"),
                Z("canal", "Water Canal", MapZoneKind.Mid, 0.42f, 0.40f, -0.85f, 0.04f, 0.3f, "t_ruins", "boat", "conn"),
                Z("conn", "Connector / E-Box", MapZoneKind.Connector, 0.34f, 0.58f, -0.25f, 0.08f, 0.5f, "canal", "site_b", "mid_doors"),
                Z("app_b", "B Main", MapZoneKind.ApproachB, 0.19f, 0.42f, 0.05f, 0.05f, 0.5f, "t_spawn", "site_b"),
                Z("site_b", "B Site", MapZoneKind.SiteB, 0.21f, 0.70f, 0.0f, 0.12f, 0.5f, "app_b", "conn", "palace", "ct_spawn"),
                Z("palace", "Palace", MapZoneKind.Connector, 0.26f, 0.82f, 0.20f, 0.08f, 0.5f, "site_b", "ct_spawn"),
                Z("app_a", "A Main / Plateau", MapZoneKind.ApproachA, 0.79f, 0.46f, 0.0f, 0.06f, 0.6f, "boat", "mid", "site_a"),
                Z("site_a", "A Site", MapZoneKind.SiteA, 0.76f, 0.76f, 0.35f, 0.11f, 0.5f, "app_a", "mid_doors", "heaven", "ct_spawn"),
                Z("heaven", "Heaven A", MapZoneKind.SiteA, 0.85f, 0.85f, 0.75f, 0.12f, 0.75f, "site_a", "ct_spawn"),
                Z("ct_spawn", "CT Spawn", MapZoneKind.CTSpawn, 0.52f, 0.87f, 0.10f, 0.08f, 0.5f, "palace", "site_b", "mid_doors", "site_a", "heaven"));
        }
    }
}
