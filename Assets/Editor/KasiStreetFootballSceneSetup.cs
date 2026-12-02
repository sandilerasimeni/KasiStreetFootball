using System;
using System.Collections.Generic;
using KasiStreetFootball;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class KasiStreetFootballSceneSetup
{
    private const string ScenePath = "Assets/Scenes/KasiStreetFootball.unity";
    private const string MaterialFolder = "Assets/StreetFootball/Materials";
    private const string RebuildAfterPlayModeSessionKey = "KasiStreetFootball.RebuildAfterPlayMode";

    static KasiStreetFootballSceneSetup()
    {
        CompilationPipeline.compilationFinished += OnCompilationFinished;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.delayCall += InitializeStarterScene;
    }

    [MenuItem("Kasi Street Football/Create or Rebuild Starter Scene %#k")]
    public static void CreateOrRebuildStarterScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (EditorApplication.isPlaying)
            {
                SessionState.SetBool(RebuildAfterPlayModeSessionKey, true);
                EditorApplication.isPlaying = false;
            }
            return;
        }

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AddRequiredTags();
        EnsureMaterialFolder();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (SceneManager.GetActiveScene() != scene && !SceneManager.SetActiveScene(scene))
            throw new InvalidOperationException("Could not activate the new Kasi Street Football scene.");

        try
        {
            BuildCourt();
            BuildBall();
            BuildCameraAndLighting();
            BuildTeams();
            BuildPresentation();
            BuildMobileUI();
            BuildMatchFlow();
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuildSettings();
            AssetDatabase.SaveAssets();
            SceneManager.SetActiveScene(scene);
            Debug.Log("Created Kasi Street Football starter scene at " + ScenePath);
        }
        finally
        {
            if (scene.IsValid() && scene.isLoaded)
                SceneManager.SetActiveScene(scene);
        }
    }

    private static void OnCompilationFinished(object context)
    {
        EditorApplication.delayCall += CreateStarterSceneIfMissing;
        EditorApplication.delayCall += InitializeStarterScene;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode
            || !SessionState.GetBool(RebuildAfterPlayModeSessionKey, false))
            return;

        SessionState.SetBool(RebuildAfterPlayModeSessionKey, false);
        EditorApplication.delayCall += CreateOrRebuildStarterScene;
    }

    private static void CreateStarterSceneIfMissing()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            return;

        CreateOrRebuildStarterScene();
    }

    private static void InitializeStarterScene()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            CreateOrRebuildStarterScene();
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path == ScenePath || !string.IsNullOrEmpty(activeScene.path))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    private static void BuildCourt()
    {
        Material ground = GetMaterial("Court Tarmac", new Color(0.30f, 0.18f, 0.12f), 0.05f);
        Material paint = GetMaterial("Court Markings", new Color(0.92f, 0.78f, 0.50f), 0.1f);
        Material cage = GetMaterial("Cage Metal", new Color(0.16f, 0.20f, 0.19f), 0.7f);
        Material fence = GetMaterial("Chain Link", new Color(0.26f, 0.31f, 0.29f), 0.65f);
        Material concrete = GetMaterial("Stand Concrete", new Color(0.25f, 0.23f, 0.20f), 0.08f);
        Material seatRed = GetMaterial("Stand Seat Red", new Color(0.64f, 0.18f, 0.10f), 0.12f);
        Material seatGold = GetMaterial("Stand Seat Gold", new Color(0.91f, 0.57f, 0.16f), 0.12f);
        Material wall = GetMaterial("Urban Backdrop", new Color(0.22f, 0.20f, 0.19f), 0.05f);
        Material accent = GetMaterial("Stadium Accent", new Color(0.96f, 0.47f, 0.12f), 0.2f);

        CreateBlock("Dusty Tarmac", new Vector3(0f, -0.15f, 0f), new Vector3(16f, 0.3f, 24f), ground);
        CreateBlock("West Cage Rail", new Vector3(-8f, 0.12f, 0f), new Vector3(0.18f, 0.24f, 24.5f), cage);
        CreateBlock("East Cage Rail", new Vector3(8f, 0.12f, 0f), new Vector3(0.18f, 0.24f, 24.5f), cage);
        CreateBlock("North Cage Rail", new Vector3(0f, 0.12f, 12.25f), new Vector3(16f, 0.24f, 0.18f), cage);
        CreateBlock("South Cage Rail", new Vector3(0f, 0.12f, -12.25f), new Vector3(16f, 0.24f, 0.18f), cage);
        CreateBlock("West Top Rail", new Vector3(-8f, 3.05f, 0f), new Vector3(0.24f, 0.12f, 24.5f), cage);
        CreateBlock("East Top Rail", new Vector3(8f, 3.05f, 0f), new Vector3(0.24f, 0.12f, 24.5f), cage);
        CreateBlock("North Top Rail", new Vector3(0f, 3.05f, 12.25f), new Vector3(16f, 0.12f, 0.24f), cage);
        CreateBlock("South Top Rail", new Vector3(0f, 3.05f, -12.25f), new Vector3(16f, 0.12f, 0.24f), cage);

        for (int z = -11; z <= 11; z += 2)
        {
            CreateBlock("West Fence Post", new Vector3(-8f, 1.55f, z), new Vector3(0.25f, 3f, 0.12f), cage);
            CreateBlock("East Fence Post", new Vector3(8f, 1.55f, z), new Vector3(0.25f, 3f, 0.12f), cage);
        }

        for (int y = 0; y <= 3; y++)
        {
            float railY = 0.35f + y * 0.8f;
            CreateBlock("West Mesh Rail", new Vector3(-8f, railY, 0f), new Vector3(0.045f, 0.045f, 24f), fence, false);
            CreateBlock("East Mesh Rail", new Vector3(8f, railY, 0f), new Vector3(0.045f, 0.045f, 24f), fence, false);
            CreateBlock("North Mesh Rail", new Vector3(0f, railY, 12.25f), new Vector3(16f, 0.045f, 0.045f), fence, false);
            CreateBlock("South Mesh Rail", new Vector3(0f, railY, -12.25f), new Vector3(16f, 0.045f, 0.045f), fence, false);
        }

        for (int x = -7; x <= 7; x += 2)
        {
            CreateBlock("North Fence Post", new Vector3(x, 1.55f, 12.25f), new Vector3(0.12f, 3f, 0.25f), cage);
            CreateBlock("South Fence Post", new Vector3(x, 1.55f, -12.25f), new Vector3(0.12f, 3f, 0.25f), cage);
        }

        CreateBlock("Halfway Line", new Vector3(0f, 0.012f, 0f), new Vector3(16f, 0.025f, 0.08f), paint, false);
        CreateBlock("North Goal Line", new Vector3(0f, 0.012f, 10.5f), new Vector3(16f, 0.025f, 0.08f), paint, false);
        CreateBlock("South Goal Line", new Vector3(0f, 0.012f, -10.5f), new Vector3(16f, 0.025f, 0.08f), paint, false);
        CreateBlock("West Touch Line", new Vector3(-7.5f, 0.012f, 0f), new Vector3(0.08f, 0.025f, 24f), paint, false);
        CreateBlock("East Touch Line", new Vector3(7.5f, 0.012f, 0f), new Vector3(0.08f, 0.025f, 24f), paint, false);
        CreateCenterCircle(paint);

        CreateGoalStructure("North", 1f, cage, fence, paint);
        CreateGoalStructure("South", -1f, cage, fence, paint);
        BuildStadium(cage, concrete, seatRed, seatGold, wall, accent);
    }

    private static void BuildTeams()
    {
        TeamManager home = CreateTeam(
            "Home Team", 0, true,
            GetMaterial("Home Team", new Color(0.035f, 0.31f, 0.76f), 0.22f),
            GetMaterial("Home Team Trim", new Color(0.96f, 0.72f, 0.20f), 0.25f),
            true);
        TeamManager away = CreateTeam(
            "Away Team", 1, false,
            GetMaterial("Away Team", new Color(0.72f, 0.11f, 0.16f), 0.22f),
            GetMaterial("Away Team Trim", new Color(0.92f, 0.87f, 0.72f), 0.2f),
            false);

        SetReference(home, "ball", FindBall());
        SetReference(away, "ball", FindBall());
    }

    private static void CreateCenterCircle(Material paint)
    {
        const int segmentCount = 40;
        const float radius = 1.75f;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = (i + 0.5f) * Mathf.PI * 2f / segmentCount;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0.018f, Mathf.Sin(angle) * radius);
            float segmentLength = 2f * radius * Mathf.Sin(Mathf.PI / segmentCount);
            GameObject segment = CreateBlock(
                "Center Circle Marking",
                position,
                new Vector3(segmentLength, 0.018f, 0.045f),
                paint,
                false);
            segment.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
        }
        CreateBlock("Center Spot", new Vector3(0f, 0.025f, 0f), new Vector3(0.13f, 0.02f, 0.13f), paint, false);
    }

    private static void CreateGoalStructure(string endName, float direction, Material metal, Material net, Material paint)
    {
        float goalZ = direction * 10.85f;
        float rearZ = direction * 11.9f;
        Material postMaterial = GetMaterial("Goal Frame", new Color(0.91f, 0.84f, 0.67f), 0.42f);
        Material goalPaint = paint;

        CreateBlock(endName + " Goal Left Post", new Vector3(-2.45f, 0.95f, goalZ), new Vector3(0.14f, 1.9f, 0.14f), postMaterial);
        CreateBlock(endName + " Goal Right Post", new Vector3(2.45f, 0.95f, goalZ), new Vector3(0.14f, 1.9f, 0.14f), postMaterial);
        CreateBlock(endName + " Goal Crossbar", new Vector3(0f, 1.9f, goalZ), new Vector3(5f, 0.14f, 0.14f), postMaterial);
        CreateBlock(endName + " Goal Net Back", new Vector3(0f, 0.95f, rearZ), new Vector3(4.9f, 0.05f, 0.05f), net, false);
        CreateBlock(endName + " Goal Net Roof", new Vector3(0f, 1.85f, direction * 11.4f), new Vector3(4.9f, 0.05f, 1.1f), net, false);
        for (int x = -2; x <= 2; x++)
            CreateBlock(endName + " Goal Net Vertical", new Vector3(x, 0.95f, rearZ), new Vector3(0.035f, 1.8f, 0.035f), net, false);
        for (int y = 0; y <= 3; y++)
            CreateBlock(endName + " Goal Net Horizontal", new Vector3(0f, 0.35f + y * 0.4f, rearZ), new Vector3(4.8f, 0.035f, 0.035f), net, false);

        CreateBlock(endName + " Goal Box Front", new Vector3(0f, 0.02f, direction * 8.6f), new Vector3(5f, 0.02f, 0.045f), goalPaint, false);
        CreateBlock(endName + " Goal Box Left", new Vector3(-2.5f, 0.02f, direction * 9.7f), new Vector3(0.045f, 0.02f, 2.2f), goalPaint, false);
        CreateBlock(endName + " Goal Box Right", new Vector3(2.5f, 0.02f, direction * 9.7f), new Vector3(0.045f, 0.02f, 2.2f), goalPaint, false);
        CreateGoalZone(endName + " Goal", new Vector3(0f, 0.9f, direction * 11.4f));
    }

    private static void BuildStadium(Material metal, Material concrete, Material seatRed, Material seatGold, Material wall, Material accent)
    {
        Material[] crowdMaterials =
        {
            GetMaterial("Crowd Blue", new Color(0.10f, 0.30f, 0.55f), 0.05f),
            GetMaterial("Crowd Red", new Color(0.60f, 0.16f, 0.13f), 0.05f),
            GetMaterial("Crowd Gold", new Color(0.86f, 0.55f, 0.18f), 0.05f),
            GetMaterial("Crowd Cream", new Color(0.75f, 0.68f, 0.52f), 0.05f)
        };
        Material black = GetMaterial("Stadium Dark Metal", new Color(0.075f, 0.085f, 0.082f), 0.4f);

        for (int side = -1; side <= 1; side += 2)
        {
            float sign = side;
            CreateBlock("Terrace Foundation", new Vector3(sign * 11.45f, 0.65f, 0f), new Vector3(5f, 1.3f, 20f), concrete);
            for (int tier = 0; tier < 3; tier++)
            {
                float x = sign * (9.25f + tier * 0.92f);
                float y = 1.42f + tier * 0.48f;
                CreateBlock("Terrace Tier", new Vector3(x, y, 0f), new Vector3(0.96f, 0.28f, 18.5f), tier % 2 == 0 ? seatRed : seatGold);
                CreateBlock("Terrace Front Lip", new Vector3(sign * (8.77f + tier * 0.92f), y + 0.17f, 0f), new Vector3(0.08f, 0.34f, 18.5f), metal);

                for (int seat = 0; seat < 9; seat++)
                {
                    float z = -8f + seat * 2f + ((tier % 2) * 0.35f);
                    float personY = y + 0.65f;
                    GameObject spectator = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    spectator.name = "Terrace Supporter";
                    spectator.transform.position = new Vector3(x, personY, z);
                    spectator.transform.localScale = new Vector3(0.36f, 0.42f, 0.34f);
                    spectator.GetComponent<Renderer>().sharedMaterial = crowdMaterials[(seat + tier * 2 + (side > 0 ? 1 : 0)) % crowdMaterials.Length];
                    UnityEngine.Object.DestroyImmediate(spectator.GetComponent<Collider>());
                    CreateVisualPart(spectator.transform, PrimitiveType.Sphere, "Supporter Head",
                        new Vector3(0f, 0.53f, 0f), Vector3.one * 0.34f, crowdMaterials[(seat + 1) % crowdMaterials.Length]);
                }
            }

            CreateBlock("Upper Terrace Beam", new Vector3(sign * 12.2f, 3.65f, 0f), new Vector3(0.22f, 0.22f, 19.8f), black);
            CreateBlock("Stand Front Banner", new Vector3(sign * 8.88f, 3.05f, 0f), new Vector3(0.12f, 0.75f, 13f), accent, false);
            CreateStadiumSign(sign, black, accent);
            CreateBlock("Stadium Back Wall", new Vector3(sign * 15.1f, 3.6f, 0f), new Vector3(0.4f, 7.2f, 24f), wall);
            for (int z = -10; z <= 10; z += 2)
                CreateBlock("Backdrop Seam", new Vector3(sign * 14.88f, 3.6f, z), new Vector3(0.04f, 7.1f, 0.045f), metal, false);
            CreateBlock("Painted Mural Stripe", new Vector3(sign * 14.86f, 4.1f, 0f), new Vector3(0.06f, 0.18f, 17f), accent, false);
        }

        for (int end = -1; end <= 1; end += 2)
        {
            float z = end * 14f;
            CreateBlock("Stadium End Wall", new Vector3(0f, 3.5f, z), new Vector3(31f, 7f, 0.45f), wall);
            CreateBlock("End Wall Accent", new Vector3(0f, 4.6f, z - end * 0.25f), new Vector3(25f, 0.2f, 0.08f), accent, false);
            CreateBlock("End Wall Panel", new Vector3(0f, 2.2f, z - end * 0.25f), new Vector3(9f, 1.7f, 0.08f), black, false);
        }

        BuildFloodlight(new Vector3(-9.1f, 0f, -12.8f), new Color(1f, 0.78f, 0.49f), metal);
        BuildFloodlight(new Vector3(9.1f, 0f, -12.8f), new Color(1f, 0.78f, 0.49f), metal);
        BuildFloodlight(new Vector3(-9.1f, 0f, 12.8f), new Color(0.70f, 0.82f, 1f), metal);
        BuildFloodlight(new Vector3(9.1f, 0f, 12.8f), new Color(0.70f, 0.82f, 1f), metal);
    }

    private static void CreateStadiumSign(float side, Material dark, Material accent)
    {
        float x = side * 14.84f;
        CreateBlock("Kasi League Sign", new Vector3(x, 5.45f, 0f), new Vector3(0.08f, 1.15f, 12f), dark, false);
        CreateBlock("Kasi League Sign Top Stripe", new Vector3(x - side * 0.05f, 6.05f, 0f),
            new Vector3(0.06f, 0.08f, 11.6f), accent, false);
        CreateBlock("Kasi League Sign Bottom Stripe", new Vector3(x - side * 0.05f, 4.85f, 0f),
            new Vector3(0.06f, 0.08f, 11.6f), accent, false);

        GameObject lettering = new GameObject("KASI STREET LEAGUE Sign");
        lettering.transform.position = new Vector3(x - side * 0.075f, 5.48f, 0f);
        lettering.transform.rotation = Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
        TextMesh text = lettering.AddComponent<TextMesh>();
        text.text = "K A S I   /   S T R E E T   L E A G U E";
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = 0.3f;
        text.fontSize = 40;
        text.color = new Color(1f, 0.88f, 0.62f);
    }

    private static void BuildFloodlight(Vector3 basePosition, Color lightColor, Material metal)
    {
        CreateBlock("Floodlight Mast", basePosition + Vector3.up * 4.2f, new Vector3(0.18f, 8.4f, 0.18f), metal);
        CreateBlock("Floodlight Crossarm", basePosition + Vector3.up * 8.2f, new Vector3(1.3f, 0.16f, 0.18f), metal);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 lampPosition = basePosition + new Vector3(i * 0.4f, 8.05f, 0f);
            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = "Floodlight";
            lamp.transform.position = lampPosition;
            lamp.transform.localScale = new Vector3(0.32f, 0.22f, 0.12f);
            lamp.GetComponent<Renderer>().sharedMaterial = GetMaterial("Floodlight Lens", lightColor, 0.05f);
            UnityEngine.Object.DestroyImmediate(lamp.GetComponent<Collider>());
        }

        GameObject lightObject = new GameObject("Court Floodlight");
        lightObject.transform.position = basePosition + new Vector3(0f, 7.8f, 0f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lightColor;
        light.intensity = 5f;
        light.range = 17f;
        light.shadows = LightShadows.None;
    }

    private static TeamManager CreateTeam(string name, int teamId, bool attacksPositiveZ, Material uniform, Material trim, bool humanTeam)
    {
        GameObject teamObject = new GameObject(name);
        TeamManager manager = teamObject.AddComponent<TeamManager>();
        Material shorts = GetMaterial(name + " Shorts", new Color(0.075f, 0.085f, 0.105f), 0.12f);
        Material skin = GetMaterial("Player Skin", new Color(0.47f, 0.29f, 0.20f), 0.05f);
        Material hair = GetMaterial("Player Hair", new Color(0.075f, 0.055f, 0.045f), 0.03f);
        Material shoes = GetMaterial("Player Boots", new Color(0.055f, 0.06f, 0.065f), 0.18f);
        Material socks = GetMaterial(name + " Socks", Color.white, 0.12f);
        Material goalkeeperJersey = GetMaterial(name + " Goalkeeper", new Color(0.22f, 0.62f, 0.28f), 0.2f);
        List<PlayerController> players = new List<PlayerController>(5);
        Vector3[] basePositions =
        {
            new Vector3(0f, 1f, -9f),
            new Vector3(0f, 1f, -4.5f),
            new Vector3(-3f, 1f, -1.5f),
            new Vector3(3f, 1f, -1.5f),
            new Vector3(0f, 1f, 2.5f)
        };
        PlayerRole[] roles =
        {
            PlayerRole.Goalkeeper,
            PlayerRole.Defender,
            PlayerRole.MidfielderLeft,
            PlayerRole.MidfielderRight,
            PlayerRole.Striker
        };

        for (int i = 0; i < basePositions.Length; i++)
        {
            Vector3 position = basePositions[i];
            if (!attacksPositiveZ)
                position.z = -position.z;
            if (humanTeam && i == (int)PlayerRole.MidfielderLeft)
                position = new Vector3(0f, 1f, -0.65f);

            GameObject playerObject = new GameObject(name + " " + roles[i]);
            playerObject.transform.position = position;
            playerObject.transform.rotation = Quaternion.Euler(0f, attacksPositiveZ ? 0f : 180f, 0f);
            CharacterController character = playerObject.AddComponent<CharacterController>();
            character.height = 1.82f;
            character.radius = 0.3f;
            character.center = new Vector3(0f, -0.02f, 0f);
            PlayerController player = playerObject.AddComponent<PlayerController>();
            SetInt(player, "teamId", teamId);
            SetReference(player, "movementCamera", GameObject.FindGameObjectWithTag("MainCamera") != null
                ? GameObject.FindGameObjectWithTag("MainCamera").transform
                : null);
            CreatePlayerVisual(
                playerObject.transform,
                i == (int)PlayerRole.Goalkeeper ? goalkeeperJersey : uniform,
                trim,
                shorts,
                skin,
                hair,
                shoes,
                socks,
                i + 1);

            SkillMoveController skills = playerObject.AddComponent<SkillMoveController>();
            if (!humanTeam || i != (int)PlayerRole.MidfielderLeft)
            {
                AIPlayerStateMachine ai = playerObject.AddComponent<AIPlayerStateMachine>();
                SetReference(ai, "player", player);
                SetReference(ai, "teamManager", manager);
                SetReference(ai, "ball", FindBall());
                SetEnum(ai, "role", (int)roles[i]);
            }

            players.Add(player);
        }

        SerializedObject serialized = new SerializedObject(manager);
        SetInt(serialized, "teamId", teamId);
        SetBool(serialized, "attacksPositiveZ", attacksPositiveZ);
        SetBool(serialized, "playerControlledTeam", humanTeam);
        SetObjectArray(serialized, "players", players);
        SetReference(serialized, "ball", FindBall());
        serialized.ApplyModifiedPropertiesWithoutUndo();
        manager.SetActivePlayer(players[(int)PlayerRole.MidfielderLeft]);
        return manager;
    }

    private static void BuildMatchFlow()
    {
        GameObject kickoffObject = new GameObject("Match Kickoff");
        KickoffController kickoff = kickoffObject.AddComponent<KickoffController>();
        SetReference(kickoff, "ball", FindBall());
        SetReference(kickoff, "kickoffPlayer", FindPlayerWithTeamIdAndRole(0, PlayerRole.MidfielderLeft));

        GameObject matchFlowObject = new GameObject("Match Flow");
        MatchFlowController matchFlow = matchFlowObject.AddComponent<MatchFlowController>();
        SetReference(matchFlow, "ball", FindBall());
        SetReference(matchFlow, "homeTeam", FindTeamManager(0));
        SetReference(matchFlow, "awayTeam", FindTeamManager(1));
        SetReference(matchFlow, "scoreLabel", GameObject.Find("Scoreboard")?.GetComponent<Text>());
        SetReference(matchFlow, "statusLabel", GameObject.Find("Match Event Status")?.GetComponent<Text>());
    }

    private static void BuildBall()
    {
        Material ballMaterial = GetMaterial("Street Ball", new Color(0.95f, 0.83f, 0.39f), 0.35f);
        GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballObject.name = "Match Ball";
        ballObject.transform.position = new Vector3(0f, 0.14f, 0f);
        ballObject.transform.localScale = Vector3.one * 0.24f;
        ballObject.GetComponent<Renderer>().sharedMaterial = ballMaterial;
        Rigidbody body = ballObject.AddComponent<Rigidbody>();
        body.mass = 0.43f;
        body.linearDamping = 0.15f;
        body.angularDamping = 0.08f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        ballObject.AddComponent<BallController>();
    }

    private static void BuildCameraAndLighting()
    {
        GameObject lightObject = new GameObject("Golden Hour Sun");
        Light sun = lightObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.color = new Color(1f, 0.82f, 0.62f);
        lightObject.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(12f, 9f, -3f);
        cameraObject.transform.rotation = Quaternion.LookRotation(Vector3.zero - cameraObject.transform.position);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 55f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 150f;
        cameraObject.AddComponent<AudioListener>();
        KasiBroadcastCamera broadcastCamera = cameraObject.AddComponent<KasiBroadcastCamera>();
        SetReference(broadcastCamera, "ball", FindBall());
        SetVector3(broadcastCamera, "elevatedSideOffset", new Vector3(16f, 12f, -3f));

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.43f, 0.49f, 0.56f);
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.36f, 0.26f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.15f, 0.12f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.56f, 0.43f, 0.31f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.008f;
    }

    private static void BuildPresentation()
    {
        GameObject environmentObject = new GameObject("Court Presentation");
        CourtEnvironmentController presentation = environmentObject.AddComponent<CourtEnvironmentController>();
        SetReference(presentation, "broadcastCamera", UnityEngine.Object.FindAnyObjectByType<KasiBroadcastCamera>());

        GameObject dustObject = new GameObject("Dust Puff");
        ParticleSystem dust = dustObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = dust.main;
        main.duration = 0.6f;
        main.startLifetime = 0.45f;
        main.startSpeed = 1.4f;
        main.startSize = 0.16f;
        main.startColor = new Color(0.65f, 0.43f, 0.24f, 0.7f);
        main.maxParticles = 24;
        main.loop = false;
        ParticleSystem.EmissionModule emission = dust.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = dust.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.3f;
        SetReference(presentation, "dustPuff", dust);
    }

    private static void BuildMobileUI()
    {
        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();

        GameObject canvasObject = new GameObject("Mobile HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        PlayerController controlledPlayer = FindPlayerWithTeamIdAndRole(0, PlayerRole.MidfielderLeft);
        TeamManager teamManager = FindTeamManager(0);
        BallController ball = FindBall();

        GameObject joystickArea = new GameObject("Floating Joystick Area", typeof(RectTransform), typeof(Image));
        RectTransform areaRect = joystickArea.GetComponent<RectTransform>();
        areaRect.SetParent(canvas.transform, false);
        areaRect.anchorMin = Vector2.zero;
        areaRect.anchorMax = new Vector2(0.5f, 1f);
        areaRect.offsetMin = Vector2.zero;
        areaRect.offsetMax = Vector2.zero;
        Image areaImage = joystickArea.GetComponent<Image>();
        areaImage.color = new Color(1f, 1f, 1f, 0.005f);
        areaImage.raycastTarget = true;
        MobileInputHandler input = joystickArea.AddComponent<MobileInputHandler>();

        GameObject stickBase = CreateUIImage("Joystick Base", areaRect, new Color(0.05f, 0.05f, 0.05f, 0.38f));
        RectTransform baseRect = stickBase.GetComponent<RectTransform>();
        baseRect.anchorMin = baseRect.anchorMax = new Vector2(0.5f, 0.5f);
        baseRect.sizeDelta = new Vector2(170f, 170f);
        GameObject stickHandle = CreateUIImage("Joystick Handle", stickBase.transform, new Color(0.9f, 0.88f, 0.78f, 0.72f));
        RectTransform handleRect = stickHandle.GetComponent<RectTransform>();
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(76f, 76f);

        SetReference(input, "player", controlledPlayer);
        SetReference(input, "skillMoves", controlledPlayer != null ? controlledPlayer.GetComponent<SkillMoveController>() : null);
        SetReference(input, "ball", ball);
        SetReference(input, "teamManager", teamManager);
        SetReference(input, "joystickArea", areaRect);
        SetReference(input, "joystickBase", baseRect);
        SetReference(input, "joystickHandle", handleRect);

        GameObject scoreboardObject = CreateHudLabel("Scoreboard", canvas.transform, -34f);
        scoreboardObject.GetComponent<Text>().text = "HOME  0  -  0  AWAY";

        GameObject difficultyStatusObject = CreateHudLabel("Match Status", canvas.transform, -78f);
        AdaptiveDifficultyController difficulty = difficultyStatusObject.AddComponent<AdaptiveDifficultyController>();
        SetInt(difficulty, "humanTeamId", 0);
        SetReference(difficulty, "statusLabel", difficultyStatusObject.GetComponent<Text>());

        GameObject matchEventStatusObject = CreateHudLabel("Match Event Status", canvas.transform, -116f);
        matchEventStatusObject.GetComponent<Text>().fontSize = 19;

        CreateActionButton(canvas.transform, input, MobileActionButton.Action.A, new Vector2(0.83f, 0.19f));
        CreateActionButton(canvas.transform, input, MobileActionButton.Action.B, new Vector2(0.94f, 0.11f));
        CreateActionButton(canvas.transform, input, MobileActionButton.Action.C, new Vector2(0.94f, 0.29f));

        GameObject sprint = CreateButton("Sprint Toggle", canvas.transform, new Vector2(0.88f, 0.92f), new Vector2(165f, 64f), "SPRINT");
        SetReference(input, "sprintButton", sprint.GetComponent<Button>());
        CreatePowerGauge(canvas.transform, input);
    }

    private static GameObject CreateHudLabel(string name, Transform parent, float verticalOffset)
    {
        GameObject labelObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, verticalOffset);
        rect.sizeDelta = new Vector2(520f, 54f);

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 25;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.91f, 0.69f);
        label.raycastTarget = false;
        return labelObject;
    }

    private static void CreateActionButton(Transform parent, MobileInputHandler input, MobileActionButton.Action action, Vector2 anchor)
    {
        GameObject buttonObject = CreateButton("Action " + action, parent, anchor, new Vector2(142f, 142f), action.ToString());
        MobileActionButton actionButton = buttonObject.AddComponent<MobileActionButton>();
        SetReference(actionButton, "inputHandler", input);
        SetEnum(actionButton, "action", (int)action);
        SetReference(actionButton, "label", buttonObject.GetComponentInChildren<Text>());
        actionButton.RefreshLabel();
    }

    private static void CreatePowerGauge(Transform parent, MobileInputHandler input)
    {
        GameObject gaugeObject = new GameObject("Shot Power", typeof(RectTransform), typeof(Slider), typeof(MobilePowerGauge));
        RectTransform rect = gaugeObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.79f, 0.42f);
        rect.sizeDelta = new Vector2(250f, 26f);

        Image background = gaugeObject.AddComponent<Image>();
        background.color = new Color(0.03f, 0.03f, 0.03f, 0.75f);
        GameObject fillObject = CreateUIImage("Fill", gaugeObject.transform, new Color(0.95f, 0.67f, 0.17f, 1f));
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);

        Slider slider = gaugeObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.fillRect = fillRect;
        slider.targetGraphic = background;
        slider.interactable = false;
        MobilePowerGauge gauge = gaugeObject.GetComponent<MobilePowerGauge>();
        SetReference(gauge, "inputHandler", input);
    }

    private static GameObject CreateButton(string name, Transform parent, Vector2 anchor, Vector2 size, string initialLabel)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = size;
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.08f, 0.09f, 0.09f, 0.78f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.SetParent(buttonObject.transform, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(4f, 4f);
        labelRect.offsetMax = new Vector2(-4f, -4f);
        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = initialLabel;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.fontSize = size.x < 150f ? 22 : 18;
        label.raycastTarget = false;
        return buttonObject;
    }

    private static GameObject CreateUIImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return imageObject;
    }

    private static void CreatePlayerVisual(
        Transform parent,
        Material jersey,
        Material trim,
        Material shorts,
        Material skin,
        Material hair,
        Material shoes,
        Material socks,
        int shirtNumber)
    {
        CreateVisualPart(parent, PrimitiveType.Capsule, "Jersey", new Vector3(0f, 0.16f, 0f),
            new Vector3(0.30f, 0.36f, 0.23f), jersey);
        CreateVisualPart(parent, PrimitiveType.Cube, "Shorts", new Vector3(0f, -0.29f, 0f),
            new Vector3(0.42f, 0.25f, 0.30f), shorts);
        CreateVisualPart(parent, PrimitiveType.Cube, "Jersey Hem", new Vector3(0f, -0.13f, 0.015f),
            new Vector3(0.43f, 0.065f, 0.31f), trim);
        CreateVisualPart(parent, PrimitiveType.Cube, "Chest Stripe", new Vector3(0f, 0.22f, 0.232f),
            new Vector3(0.42f, 0.065f, 0.018f), trim);
        CreateVisualPart(parent, PrimitiveType.Capsule, "Left Sleeve", new Vector3(-0.34f, 0.22f, 0f),
            new Vector3(0.14f, 0.22f, 0.15f), jersey, Quaternion.Euler(0f, 0f, -18f));
        CreateVisualPart(parent, PrimitiveType.Capsule, "Right Sleeve", new Vector3(0.34f, 0.22f, 0f),
            new Vector3(0.14f, 0.22f, 0.15f), jersey, Quaternion.Euler(0f, 0f, 18f));
        CreateVisualPart(parent, PrimitiveType.Capsule, "Left Forearm", new Vector3(-0.43f, -0.08f, 0f),
            new Vector3(0.105f, 0.21f, 0.11f), skin, Quaternion.Euler(0f, 0f, -10f));
        CreateVisualPart(parent, PrimitiveType.Capsule, "Right Forearm", new Vector3(0.43f, -0.08f, 0f),
            new Vector3(0.105f, 0.21f, 0.11f), skin, Quaternion.Euler(0f, 0f, 10f));
        CreateVisualPart(parent, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.67f, 0f),
            new Vector3(0.23f, 0.27f, 0.23f), skin);
        CreateVisualPart(parent, PrimitiveType.Sphere, "Hair", new Vector3(0f, 0.78f, -0.015f),
            new Vector3(0.24f, 0.14f, 0.24f), hair);
        CreateVisualPart(parent, PrimitiveType.Sphere, "Left Eye", new Vector3(-0.065f, 0.69f, 0.194f),
            new Vector3(0.026f, 0.026f, 0.018f), hair);
        CreateVisualPart(parent, PrimitiveType.Sphere, "Right Eye", new Vector3(0.065f, 0.69f, 0.194f),
            new Vector3(0.026f, 0.026f, 0.018f), hair);

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 0.13f;
            CreateVisualPart(parent, PrimitiveType.Capsule, "Sock", new Vector3(x, -0.62f, 0f),
                new Vector3(0.105f, 0.19f, 0.115f), socks);
            CreateVisualPart(parent, PrimitiveType.Capsule, "Shin", new Vector3(x, -0.78f, 0f),
                new Vector3(0.095f, 0.12f, 0.105f), skin);
            CreateVisualPart(parent, PrimitiveType.Cube, "Boot", new Vector3(x, -0.90f, 0.09f),
                new Vector3(0.19f, 0.12f, 0.33f), shoes);
            CreateVisualPart(parent, PrimitiveType.Cube, "Boot Sole", new Vector3(x, -0.963f, 0.09f),
                new Vector3(0.195f, 0.025f, 0.33f), trim);
        }

        GameObject numberObject = new GameObject("Shirt Number");
        numberObject.transform.SetParent(parent, false);
        numberObject.transform.localPosition = new Vector3(0f, 0.12f, 0.238f);
        TextMesh number = numberObject.AddComponent<TextMesh>();
        number.text = shirtNumber.ToString("00");
        number.anchor = TextAnchor.MiddleCenter;
        number.alignment = TextAlignment.Center;
        number.characterSize = 0.12f;
        number.fontSize = 48;
        number.color = Color.white;
    }

    private static GameObject CreateVisualPart(
        Transform parent,
        PrimitiveType shape,
        string name,
        Vector3 localPosition,
        Vector3 localScale,
        Material material,
        Quaternion? localRotation = null)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        if (localRotation.HasValue)
            part.transform.localRotation = localRotation.Value;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
            UnityEngine.Object.DestroyImmediate(collider);
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
        return part;
    }

    private static void CreateGoalZone(string name, Vector3 position)
    {
        GameObject goal = new GameObject(name);
        goal.tag = "Goal";
        goal.transform.position = position;
        BoxCollider trigger = goal.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(5f, 2f, 0.8f);
    }

    private static GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Material material, bool withCollider = true)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.position = position;
        block.transform.localScale = scale;
        block.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = block.GetComponent<Collider>();
        collider.enabled = withCollider;
        if (!withCollider)
            UnityEngine.Object.DestroyImmediate(collider);
        if (name.Contains("Cage Rail") || name.Contains("Fence Post"))
            block.tag = "Cage";
        return block;
    }

    private static Material GetMaterial(string name, Color color, float smoothness)
    {
        string path = MaterialFolder + "/" + name.Replace(" ", string.Empty) + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.color = color;
            if (existing.HasProperty("_Smoothness"))
                existing.SetFloat("_Smoothness", smoothness);
            return existing;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            throw new InvalidOperationException("Neither URP/Lit nor Standard shader is available.");

        Material material = new Material(shader);
        material.name = name;
        material.color = color;
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureMaterialFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/StreetFootball"))
            AssetDatabase.CreateFolder("Assets", "StreetFootball");
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/StreetFootball", "Materials");
    }

    private static void AddRequiredTags()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0)
            throw new InvalidOperationException("Could not load ProjectSettings/TagManager.asset.");

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        string[] required = { "Cage", "Goalpost", "Goal" };
        foreach (string tag in required)
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                int index = tags.arraySize;
                tags.InsertArrayElementAtIndex(index);
                tags.GetArrayElementAtIndex(index).stringValue = tag;
            }
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void RegisterInBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        EditorBuildSettingsScene starterScene = null;
        scenes.RemoveAll(scene =>
        {
            if (scene.path != ScenePath)
                return false;
            starterScene = scene;
            return true;
        });
        if (starterScene == null)
            starterScene = new EditorBuildSettingsScene(ScenePath, true);
        starterScene.enabled = true;
        scenes.Insert(0, starterScene);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static BallController FindBall()
    {
        BallController ball = UnityEngine.Object.FindAnyObjectByType<BallController>();
        return ball != null ? ball : null;
    }

    private static PlayerController FindPlayerWithTeamIdAndRole(int teamId, PlayerRole role)
    {
        PlayerController[] players = UnityEngine.Object.FindObjectsByType<PlayerController>();
        foreach (PlayerController player in players)
        {
            if (player.TeamId == teamId && player.name.EndsWith(role.ToString(), StringComparison.Ordinal))
                return player;
        }
        return null;
    }

    private static TeamManager FindTeamManager(int teamId)
    {
        TeamManager[] managers = UnityEngine.Object.FindObjectsByType<TeamManager>();
        foreach (TeamManager manager in managers)
        {
            SerializedObject serialized = new SerializedObject(manager);
            if (serialized.FindProperty("teamId").intValue == teamId)
                return manager;
        }
        return null;
    }

    private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        if (target == null)
            return;
        SerializedObject serialized = new SerializedObject(target);
        SetReference(serialized, propertyName, value);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetReference(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized field: " + propertyName);
        property.objectReferenceValue = value;
    }

    private static void SetObjectArray(SerializedObject serialized, string propertyName, IList<PlayerController> values)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized array: " + propertyName);
        property.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static void SetInt(UnityEngine.Object target, string propertyName, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SetInt(serialized, propertyName, value);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(SerializedObject serialized, string propertyName, int value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized field: " + propertyName);
        property.intValue = value;
    }

    private static void SetBool(SerializedObject serialized, string propertyName, bool value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized field: " + propertyName);
        property.boolValue = value;
    }

    private static void SetVector3(UnityEngine.Object target, string propertyName, Vector3 value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized field: " + propertyName);
        property.vector3Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetEnum(UnityEngine.Object target, string propertyName, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized field: " + propertyName);
        property.enumValueIndex = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
