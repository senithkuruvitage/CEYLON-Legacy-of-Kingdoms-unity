using Ceylon.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ceylon.Gameplay.FreeKingdom
{
    // Lightweight procedural test terrain. Not a geographic reconstruction.
    [DisallowMultipleComponent]
    public sealed class FreeKingdomWorldFoundation : MonoBehaviour
    {
        private TerrainData data;
        private TerrainLayer[] layers;
        private Texture2D[] textures;
        private Material markerMaterial;
        private Material terrainMaterial;

        public Terrain WorldTerrain { get; private set; }
        public FreeKingdomWaterSystem WaterSystem { get; private set; }
        public Vector3 StartingPosition { get; private set; }
        public FreeKingdomInitialSettlement InitialSettlement { get; private set; }
        public bool UsesGeographicTerrain { get; private set; }
        // Terrain local Y=0 represents this elevation above the source datum.
        public float ElevationDatumMeters { get; private set; }
        public float GetElevationMeters(Vector3 worldPosition)
        {
            if (WorldTerrain==null || !UsesGeographicTerrain) throw new System.InvalidOperationException("Geographic terrain not initialized.");
            return ElevationDatumMeters+WorldTerrain.SampleHeight(worldPosition);
        }

        public static void Create(Scene scene, FreeKingdomSetup setup)
        {
            var root = new GameObject("[CEYLON Free Kingdom World]");
            SceneManager.MoveGameObjectToScene(root, scene);
            var world = root.AddComponent<FreeKingdomWorldFoundation>();
            try { world.Initialize(setup); }
            catch
            {
                Destroy(root);
                throw;
            }
        }

        private static float Seed(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in value ?? "") hash = (hash ^ c) * 16777619;
                return (hash % 10000) / 37f;
            }
        }

        private void Initialize(FreeKingdomSetup setup)
        {
            bool immersive=setup.civilization=="sri_lanka"&&setup.immersiveLandscape;
            var geographic = immersive?null:FreeKingdomGeographicHeightmap.Load(setup);
            FreeKingdomSriLankanLandscape landscape=null;
            UsesGeographicTerrain = geographic != null;
            ElevationDatumMeters = geographic != null ? geographic.DatumMeters : 0f;
            float size = immersive?new[]{2000f,4000f,8000f}[setup.mapSize]:geographic != null ? geographic.SizeMeters : new[] {256f,384f,512f}[setup.mapSize];
            float verticalRange = immersive?FreeKingdomSriLankanLandscape.Range:geographic != null ? geographic.RangeMeters : 48f;
            int resolution = immersive?(setup.mapSize==2?1025:513):geographic != null ? geographic.Resolution : 257;
            int alphaResolution = UsesGeographicTerrain||immersive ? 512 : 256;
            float seed = Seed(setup.spawnId);
            data = new TerrainData {
                heightmapResolution = resolution,
                alphamapResolution = alphaResolution,
                size = new Vector3(size, verticalRange, size)
            };
            float[,] heights;
            if(immersive)
            {
                landscape=gameObject.AddComponent<FreeKingdomSriLankanLandscape>();
                landscape.Configure(size,seed);
                heights=landscape.Heights(resolution);
            }
            else if (geographic != null) heights = geographic.Heights;
            else
            {
                heights = new float[resolution,resolution];
                for (int z=0; z<resolution; z++)
                for (int x=0; x<resolution; x++)
                {
                    float u = x/(float)(resolution-1), v = z/(float)(resolution-1);
                    float broad = Mathf.PerlinNoise(u*3.2f+seed,v*3.2f+seed);
                    float detail = Mathf.PerlinNoise(u*11f+seed+13,v*11f+seed+5);
                    float summit = Mathf.SmoothStep(0f,1f,broad);
                    float height = 0.08f + summit*0.34f + detail*0.055f;
                    float distance = Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.5f));
                    float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.20f,distance));
                    heights[z,x] = Mathf.Lerp(.13f,height,blend);
                }
            }
            data.SetHeights(0,0,heights);

            textures = new Texture2D[3];
            layers = new TerrainLayer[3];
            layers[0] = MakeLayer(0,new Color(.29f,.43f,.21f), "Grass");
            layers[1] = MakeLayer(1,new Color(.50f,.41f,.25f), "Earth");
            layers[2] = MakeLayer(2,new Color(.40f,.39f,.34f), "Rock");
            data.terrainLayers = layers;
            var surface=UsesGeographicTerrain?FreeKingdomLandSurface.Load(setup,size):null;
            var alpha = new float[alphaResolution,alphaResolution,3];
            for (int z=0; z<alphaResolution; z++)
            for (int x=0; x<alphaResolution; x++)
            {
                float u = x/(float)(alphaResolution-1), v = z/(float)(alphaResolution-1);
                float slope = data.GetSteepness(u,v);
                float rock,earth;
                if(immersive)
                {
                    float height=data.GetInterpolatedHeight(u,v);
                    float grain=Mathf.PerlinNoise(u*76+seed,v*76+seed+9);
                    float px=(u-.5f)*size,pz=(v-.5f)*size;
                    rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(20f,42f,slope+(grain-.5f)*5f));
                    rock=Mathf.Max(rock,Mathf.InverseLerp(235f,330f,height)*.64f);
                    earth=(1-rock)*Mathf.Lerp(.08f,.42f,Mathf.PerlinNoise(px*.022f+seed,pz*.022f+seed));
                    if(landscape.IsWater(new Vector3(px,0,pz)))earth=(1-rock)*.77f;
                }
                else if (UsesGeographicTerrain)
                {
                    float broad=Mathf.PerlinNoise(u*17f+seed+8,v*17f+seed+15);
                    float detail=Mathf.PerlinNoise(u*81f+seed+41,v*81f+seed+9);
                    float mixed=.65f*broad+.35f*detail;
                    rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(13f,34f,slope+(detail-.5f)*4f));
                    earth=(1-rock)*surface.EarthFraction(u,v,mixed)*Mathf.Lerp(.48f,.95f,mixed);
                }
                else
                {
                    rock=Mathf.InverseLerp(22f,40f,slope);
                    earth=(1-rock)*Mathf.InverseLerp(.43f,.72f,Mathf.PerlinNoise(u*13+seed,v*13+seed+29));
                }
                alpha[z,x,0] = 1-rock-earth;
                alpha[z,x,1] = earth;
                alpha[z,x,2] = rock;
            }
            data.SetAlphamaps(0,0,alpha);

            GameObject ground=Terrain.CreateTerrainGameObject(data);
            ground.name=immersive?"Sri Lankan Highlands and Lowlands":UsesGeographicTerrain?"Sri Lanka Geographic Terrain":"Prototype Terrain";
            ground.transform.SetParent(transform,false);
            ground.transform.localPosition=new Vector3(-size/2,0,-size/2);
            WorldTerrain=ground.GetComponent<Terrain>();
            WorldTerrain.heightmapPixelError=immersive?5:UsesGeographicTerrain?8:12;
            WorldTerrain.basemapDistance=immersive?380:260;
            Shader terrainShader=Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader!=null)
            {
                terrainMaterial=new Material(terrainShader);
                WorldTerrain.materialTemplate=terrainMaterial;
            }

            gameObject.AddComponent<FreeKingdomGroundBlend>().Initialize(WorldTerrain);

            Color previousAmbient=RenderSettings.ambientLight;
            AmbientMode previousAmbientMode=RenderSettings.ambientMode;
            Light previousSun=RenderSettings.sun;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=UsesGeographicTerrain?new Color(.49f,.54f,.54f):new Color(.58f,.59f,.53f);
            var sun=new GameObject("World Sun");
            sun.transform.SetParent(transform,false);
            sun.transform.rotation=Quaternion.Euler(48,-35,0);
            var light=sun.AddComponent<Light>();
            light.type=LightType.Directional;
            light.intensity=UsesGeographicTerrain?1.02f:1.1f;
            light.color=UsesGeographicTerrain?new Color(1,.97f,.90f):new Color(1,.91f,.76f);
            light.shadows=QualitySettings.shadows==ShadowQuality.Disable?LightShadows.None:LightShadows.Hard;
            light.shadowStrength=.72f;
            RenderSettings.sun=light;

            StartingPosition=new Vector3(0,WorldTerrain.SampleHeight(Vector3.zero),0);
            if(immersive)
            {
                WaterSystem=gameObject.AddComponent<FreeKingdomWaterSystem>();
                WaterSystem.InitializeLandscape(WorldTerrain,landscape);
                landscape.Build(WorldTerrain);
            }
            else if(UsesGeographicTerrain)
            {
                WaterSystem=gameObject.AddComponent<FreeKingdomWaterSystem>();
                WaterSystem.Initialize(WorldTerrain,setup);
                StartingPosition=WaterSystem.GetDryStartingPosition(StartingPosition);
            }
            if(FreeKingdomInitialSettlement.TryResolveStartingPosition(WorldTerrain,WaterSystem,
                StartingPosition,out Vector3 settlementSite))
            {
                if((settlementSite-StartingPosition).sqrMagnitude>1f)
                    Debug.Log("[CEYLON] Adjusted fixed start locally to a dry building site.");
                StartingPosition=settlementSite;
                InitialSettlement=gameObject.AddComponent<FreeKingdomInitialSettlement>();
                InitialSettlement.Initialize(WorldTerrain,StartingPosition,setup);
            }
            else
            {
                Debug.LogWarning("[CEYLON] No safe nearby building site; keeping temporary spawn marker.");
                CreateSpawnMarker(setup);
            }
            var cameraObject=new GameObject("RTS World Camera");
            cameraObject.transform.SetParent(transform,false);
            cameraObject.tag="MainCamera";
            var camera=cameraObject.AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.56f,.70f,.76f);
            camera.nearClipPlane=.3f;
            camera.farClipPlane=size*3;
            camera.fieldOfView=52f;
            camera.allowHDR=false;
            var sky=cameraObject.AddComponent<FreeKingdomTropicalSky>();
            sky.Initialize(camera);
            gameObject.AddComponent<FreeKingdomCinematicLook>().Initialize(camera);
            cameraObject.AddComponent<AudioListener>();
            var rtsCamera=cameraObject.AddComponent<FreeKingdomRTSCamera>();
            rtsCamera.Initialize(WorldTerrain,StartingPosition);
            var cycle=gameObject.AddComponent<FreeKingdomDayCycle>();
            cycle.Initialize(WorldTerrain,WaterSystem,light,camera,rtsCamera,sky,previousAmbient,previousAmbientMode,previousSun);
            if(InitialSettlement!=null)
            {
                gameObject.AddComponent<FreeKingdomUnitControl>().Initialize(
                    InitialSettlement,WorldTerrain,WaterSystem,camera,setup);
                cycle.RegisterBuilding(InitialSettlement.Shelter.transform,new Vector2(6.8f,5.6f));
            }
            gameObject.AddComponent<FreeKingdomVegetationSystem>().Initialize(
                    WorldTerrain,WaterSystem,setup,StartingPosition,rtsCamera,UsesGeographicTerrain);

            if(immersive)
                Debug.Log($"[CEYLON] Authored Sri Lankan landscape ready: {size} x {size} m, terrain resolution {resolution}.");
            else if (geographic != null)
                Debug.Log($"[CEYLON] Geographic world ready: {setup.civilization}, {size} x {size} meters, elevation {geographic.MinimumMeters:F1}–{geographic.MaximumMeters:F1} m, terrain {resolution}.");
            else
                Debug.Log($"[CEYLON] Prototype world ready: {setup.civilization}, {size} x {size} Unity units, terrain {resolution}.");
            Debug.Log("[CEYLON] RTS camera ready. WASD / arrows, mouse wheel, Q/E, middle drag.");
        }

        private TerrainLayer MakeLayer(int index,Color color,string label)
        {
            string visual=index==0?"GroundGrass":index==1?"GroundEarth":"GroundRock";
            var detailed=Resources.Load<Texture2D>("FreeKingdom/Visuals/"+visual);
            if(detailed!=null)
            {
                float tile=index==0?4.3f:index==1?6.7f:5.4f;
                return new TerrainLayer{name=label+" Natural Surface",diffuseTexture=detailed,
                    normalMapTexture=Resources.Load<Texture2D>("FreeKingdom/Visuals/"+visual+"Normal"),
                    normalScale=1.0f,tileSize=new Vector2(tile,tile),tileOffset=Vector2.zero,smoothness=0,metallic=0};
            }
            if(UsesGeographicTerrain)
            {
                string resource=index==0?"DryZone_Grass":index==1?"DryZone_Earth":"DryZone_Rock";
                var imported=Resources.Load<Texture2D>("FreeKingdom/Terrain/Textures/"+resource);
                if(imported!=null)
                {
                    imported.wrapMode=TextureWrapMode.Repeat;
                    imported.filterMode=FilterMode.Trilinear;
                    imported.anisoLevel=4;
                    float tile=index==0?7f:index==1?11f:9f;
                    // Imported assets are not in the runtime-generated texture cleanup array.
                    return new TerrainLayer {
                        name=label+" (Dry Zone)", diffuseTexture=imported,
                        tileSize=new Vector2(tile,tile),
                        tileOffset=new Vector2(index*1.7f,index*2.3f),
                        smoothness=0f,metallic=0f
                    };
                }
                Debug.LogWarning("[CEYLON] Ground texture missing: "+resource);
            }
            var texture=new Texture2D(4,4,TextureFormat.RGBA32,false) {
                name=label+" Prototype Texture", wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Bilinear
            };
            var pixels=new Color[16];
            for(int i=0;i<pixels.Length;i++) pixels[i]=color*(.91f+(i%5)*.035f);
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            textures[index]=texture;
            return new TerrainLayer { name=label, diffuseTexture=texture, tileSize=new Vector2(5,5) };
        }

        private void CreateSpawnMarker(FreeKingdomSetup setup)
        {
            var marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name="Temporary Player Spawn Marker";
            marker.transform.SetParent(transform,false);
            marker.transform.position=StartingPosition+Vector3.up*.35f;
            marker.transform.localScale=new Vector3(3,.35f,3);
            var collision=marker.GetComponent<Collider>();
            if (collision!=null) Destroy(collision);
            Shader shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if(shader==null) return;
            markerMaterial=new Material(shader);
            foreach(var slot in setup.kingdoms)
                if(slot.human && ColorUtility.TryParseHtmlString(slot.colorHex,out Color color))
                {
                    markerMaterial.color=color;
                    break;
                }
            marker.GetComponent<Renderer>().sharedMaterial=markerMaterial;
        }

        private void OnDestroy()
        {
            if(data!=null) Destroy(data);
            if(layers!=null) foreach(var layer in layers) if(layer!=null) Destroy(layer);
            if(textures!=null) foreach(var texture in textures) if(texture!=null) Destroy(texture);
            if(markerMaterial!=null) Destroy(markerMaterial);
            if(terrainMaterial!=null) Destroy(terrainMaterial);
        }
    }
}
