using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using RacingGame.Graphics;
using RacingGame.Helpers;
using RacingGame.Shaders;

namespace RacingGame.GameScreens
{
    /// <summary>
    /// --capture-track-audit: first screen under the loading screen. It starts the capture once
    /// the content is loaded and ends the game when the capture screen is done.
    /// </summary>
    class TrackAuditCaptureLauncher : IGameScreen
    {
        private bool launched;

        public void Update(GameTime gameTime)
        {
        }

        public bool Render()
        {
            if (launched)
                // The capture screen is gone: leaving empties the screen stack, which quits the game
                return true;

            launched = true;
            RacingGameManager.AddGameScreen(new TrackAuditCaptureScreen());
            return false;
        }
    }

    /// <summary>
    /// --capture-track-audit: renders fixed views of every built-in track with the race rendering
    /// (sky, landscape, track, objects, car, shadows, glow) but without the HUD, and saves each one
    /// as a PNG file. The cameras are written to views.json, in the game's own coordinates (Z up),
    /// so that the CasaEngine port can replay exactly the same views.
    /// Each view is saved twice: "full" (as the game looks) and "nopost" (post screen shaders off).
    /// </summary>
    class TrackAuditCaptureScreen : GameScreen
    {
        /// <summary>
        /// Frames rendered with a view before it is saved, so that the car matrix, the shadow map
        /// and the glow render targets all belong to that view.
        /// </summary>
        private const int SettleFrames = 8;

        /// <summary>
        /// --chase-views: frames before a view of the chase camera is saved. The camera moves its look vector by a tenth of the
        /// remaining distance per frame (ChaseCamera.UpdateViewMatrix): after 200 frames less than 1e-9 of the initial distance is
        /// left. The views of the start descent are posed without smoothing and use SettleFrames.
        /// </summary>
        private const int ChaseSettleFrames = 200;

        /// <summary>
        /// --chase-views: the descent time held for the chase views. Any value in (0, 1500] gives the chase branch of
        /// CarPhysics.UpdateCarMatrixAndCamera, and a value above 0 keeps the car out of the fall and finish tests of Player.Update.
        /// </summary>
        private const float ChaseZoomInTime = 1000f;

        private const int TrackBoundsSamples = 400;

        private static readonly string[] Variants = { "full", "nopost" };

        private sealed class CaptureView
        {
            public string Name;
            public Vector3 Position;
            public Vector3 Target;
            public Vector3 CarPosition;
            public Vector3 CarDirection;
            public Vector3 CarUp;
            public bool CarVisible;

            // --chase-views: the view is the game's own chase camera; the capture holds these values while the view is shown
            public bool Chase;
            public float ZoomInTime;
            public int TrackSegment;
            public float TrackSegmentPercent;
        }

        private readonly RacingGameManager.Level[] levels =
        {
            RacingGameManager.Level.Beginner,
            RacingGameManager.Level.Advanced,
            RacingGameManager.Level.Expert,
        };

        private readonly List<object> exportedTracks = new List<object>();
        private readonly List<object> exportedScenes = new List<object>();
        private List<object> exportedViews;
        private List<CaptureView> views;
        private int levelIndex = -1;
        private int viewIndex;
        private int variantIndex;
        private int frame;
        private int savedFiles;
        private bool finished;

        public TrackAuditCaptureScreen()
        {
            // Same car on every run (the menus are skipped, so nothing selected one)
            RacingGameManager.currentCarNumber = 0;
            RacingGameManager.currentCarColor = 0;
            Directory.CreateDirectory(CaptureOptions.OutputDirectory);
            Console.WriteLine("Track audit capture started: " + CaptureOptions.OutputDirectory);
        }

        protected override bool WantsToLeave()
        {
            return finished;
        }

        public override void Update(GameTime gameTime)
        {
            // Player.Update ran just before: pin the car again, the physics must not move it
            if (views != null && viewIndex < views.Count)
                PinCar(views[viewIndex]);
        }

        public override bool Render()
        {
            if (finished)
                return true;

            try
            {
                if (views == null && !BeginNextLevel())
                {
                    WriteViewsFile();
                    WriteSceneFile();
                    Console.WriteLine("Track audit capture completed: " + savedFiles + " file(s)");
                    finished = true;
                    return true;
                }

                CaptureView view = views[viewIndex];
                BaseGame.SetPostScreenShadersForCapture(variantIndex == 0);
                PinCar(view);
                // A chase view keeps the view matrix the chase camera set in Player.Update this frame
                if (!view.Chase)
                    BaseGame.ViewMatrix = Matrix.CreateLookAt(view.Position, view.Target, Vector3.UnitZ);

                RenderScene(view.CarVisible);

                int settleFrames = view.Chase && view.ZoomInTime <= 1500f ? ChaseSettleFrames : SettleFrames;
                frame++;
                if (frame == settleFrames)
                {
                    BaseGame.RequestFrameCapture(Path.Combine(CaptureOptions.OutputDirectory,
                        FileName(levels[levelIndex], view, Variants[variantIndex])));
                    savedFiles++;
                    if (view.Chase && variantIndex == 0)
                        RecordChaseView(levels[levelIndex], view);
                }
                else if (frame > settleFrames)
                {
                    Advance();
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Track audit capture failed: " + ex);
                Environment.ExitCode = 1;
                finished = true;
                return true;
            }

            return false;
        }

        /// <summary>
        /// GameScreen.Render without the sounds, the ghost car and the HUD.
        /// </summary>
        private static void RenderScene(bool carVisible)
        {
            PrepareShadows(carVisible);

            if (BaseGame.UsePostScreenShaders)
                BaseGame.UI.PostScreenGlowShader.Start();

            BaseGame.UI.RenderGameBackground();
            RacingGameManager.Landscape.Render();
            if (carVisible)
                RacingGameManager.CarModel.RenderCar(
                    RacingGameManager.currentCarNumber,
                    RacingGameManager.CarColor,
                    false,
                    RacingGameManager.Player.CarRenderMatrix);
            BaseGame.MeshRenderManager.Render();

            if (BaseGame.AllowShadowMapping)
                ShaderEffect.shadowMapping.ShowShadows();

            if (BaseGame.UsePostScreenShaders)
                BaseGame.UI.PostScreenGlowShader.Show();
        }

        /// <summary>
        /// ShadowMapShader.PrepareGameShadows, with the car's own shadow only when the car is drawn.
        /// </summary>
        private static void PrepareShadows(bool carVisible)
        {
            if (!BaseGame.AllowShadowMapping)
                return;

            ShaderEffect.shadowMapping.GenerateShadows(
                delegate
                {
                    RacingGameManager.Landscape.GenerateShadow();
                    if (carVisible)
                        RacingGameManager.CarModel.GenerateShadow(
                            RacingGameManager.Player.CarRenderMatrix);
                });

            ShaderEffect.shadowMapping.RenderShadows(
                delegate
                {
                    RacingGameManager.Landscape.UseShadow();
                    if (carVisible)
                        RacingGameManager.CarModel.UseShadow(
                            RacingGameManager.Player.CarRenderMatrix);
                });
        }

        private void Advance()
        {
            frame = 0;
            variantIndex++;
            if (variantIndex < Variants.Length)
                return;

            variantIndex = 0;
            viewIndex++;
            if (viewIndex < views.Count)
                return;

            // Level done, the next Render call loads the following one
            viewIndex = 0;
            views = null;
        }

        private bool BeginNextLevel()
        {
            levelIndex++;
            if (levelIndex >= levels.Length)
                return false;

            RacingGameManager.Level level = levels[levelIndex];

            // Same random scenery on every run, whatever was drawn from the generator before
            RandomHelper.GenerateNewRandomGenerator();
            RacingGameManager.LoadLevel(level);
            RacingGameManager.Player.Reset();
            // Keep the start light red and the car where the capture puts it
            RacingGameManager.Player.HoldCountdown = true;
            BaseGame.LightDirection = LensFlare.DefaultLightPos;

            views = CaptureOptions.TunnelViewsOnly ? BuildTunnelViews()
                : CaptureOptions.ChaseViews ? BuildChaseViews() : BuildViews();
            exportedViews = new List<object>();
            if (CaptureOptions.ChaseViews)
                // A chase view is exported when it is saved, with the camera the game computed (see RecordChaseView)
                GameLogic.ChaseCamera.ResetWobbleForCapture();
            foreach (CaptureView view in CaptureOptions.ChaseViews ? new List<CaptureView>() : views)
            {
                exportedViews.Add(new
                {
                    name = view.Name,
                    position = ToArray(view.Position),
                    target = ToArray(view.Target),
                    up = ToArray(Vector3.UnitZ),
                    car = new
                    {
                        position = ToArray(view.CarPosition),
                        direction = ToArray(view.CarDirection),
                        up = ToArray(view.CarUp),
                        visible = view.CarVisible,
                    },
                    files = new
                    {
                        full = FileName(level, view, Variants[0]),
                        nopost = FileName(level, view, Variants[1]),
                    },
                });
            }
            exportedTracks.Add(new
            {
                name = level.ToString(),
                trackLength = RacingGameManager.Landscape.TrackLength,
                views = exportedViews,
            });
            exportedScenes.Add(BuildScene(level));

            viewIndex = 0;
            variantIndex = 0;
            frame = 0;
            Console.WriteLine("Track audit capture: " + level + ", " + views.Count + " view(s)");
            return true;
        }

        private static List<CaptureView> BuildViews()
        {
            List<CaptureView> result = new List<CaptureView>();
            Landscapes.Landscape landscape = RacingGameManager.Landscape;

            // Start grid: the car is where the game puts it
            Vector3 startPos = RacingGameManager.Player.CarPosition;
            Vector3 startDir = Vector3.Normalize(RacingGameManager.Player.CarDirection);
            Vector3 startUp = Vector3.Normalize(RacingGameManager.Player.CarUpVector);
            result.Add(BehindView("start", startPos, startDir, startUp, true));

            // Three points along the track: the car is moved there because the shadow map follows it,
            // but it is not drawn (the port keeps its car on the start grid)
            float[] percents = { 0.2f, 0.5f, 0.8f };
            foreach (float percent in percents)
            {
                Matrix m = landscape.GetTrackPositionMatrix(percent, out _, out _);
                result.Add(BehindView("sector-" + (int)Math.Round(percent * 100),
                    m.Translation, Vector3.Normalize(m.Forward), Vector3.Normalize(m.Up), false));
            }

            // Whole track from above
            Vector3 min = new Vector3(float.MaxValue), max = new Vector3(float.MinValue);
            for (int i = 0; i < TrackBoundsSamples; i++)
            {
                Vector3 p = landscape.GetTrackPositionMatrix(
                    i / (float)TrackBoundsSamples, out _, out _).Translation;
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            Vector3 center = (min + max) * 0.5f;
            Vector3 size = max - min;
            float distance = Math.Max(Math.Max(size.X, size.Y) * 0.55f, 90f);
            result.Add(new CaptureView
            {
                Name = "overview",
                Position = center + new Vector3(-distance * 0.6f, -distance * 0.6f,
                    Math.Max(size.Z, 40f) + 70f),
                Target = center + Vector3.UnitZ * Math.Max(8f, size.Z * 0.1f),
                CarPosition = startPos,
                CarDirection = startDir,
                CarUp = startUp,
                CarVisible = true,
            });

            return result;
        }

        /// <summary>
        /// --tunnel-views: one view inside the longest tunnel of the track, for the light of the tunnel (the usual views never
        /// enter one). The longest range of type Tunnel of the road helpers (the first one when two are as long); the camera sits at
        /// the road point a quarter of the way into that range, 2 m above it along the up vector of the point; it looks at the first
        /// road point further along the range that is at least 15 m away from the camera point, 1.5 m above it along its up vector.
        /// The car is placed at the camera point and not drawn, as in the other views that do not show it. A track without a tunnel
        /// fails the capture.
        /// </summary>
        private static List<CaptureView> BuildTunnelViews()
        {
            const float CameraHeight = 2.0f;
            const float TargetHeight = 1.5f;
            const float MinTargetDistance = 15.0f;

            Tracks.Track track = RacingGameManager.Landscape.Track;
            List<Tracks.TrackVertex> points = track.Points;
            Tracks.TrackLine.RoadHelperPosition longest = null;
            foreach (Tracks.TrackLine.RoadHelperPosition helper in track.HelperPositions)
                if (helper.type == Tracks.TrackData.RoadHelper.HelperType.Tunnel &&
                    (longest == null || helper.endNum - helper.startNum > longest.endNum - longest.startNum))
                    longest = helper;
            if (longest == null)
                throw new InvalidOperationException("The track has no tunnel for --tunnel-views.");

            int cameraIndex = longest.startNum + (longest.endNum - longest.startNum) / 4;
            int targetIndex = cameraIndex + 1;
            while (targetIndex < longest.endNum &&
                Vector3.Distance(points[cameraIndex].pos, points[targetIndex].pos) < MinTargetDistance)
                targetIndex++;
            if (Vector3.Distance(points[cameraIndex].pos, points[targetIndex].pos) < MinTargetDistance)
                throw new InvalidOperationException("The longest tunnel is too short for --tunnel-views.");

            Tracks.TrackVertex camera = points[cameraIndex];
            Tracks.TrackVertex target = points[targetIndex];
            Console.WriteLine("Track audit capture: tunnel " + longest.startNum + "-" + longest.endNum +
                ", camera at road point " + cameraIndex + ", target at road point " + targetIndex);
            return new List<CaptureView>
            {
                new CaptureView
                {
                    Name = "tunnel",
                    Position = camera.pos + Vector3.Normalize(camera.up) * CameraHeight,
                    Target = target.pos + Vector3.Normalize(target.up) * TargetHeight,
                    CarPosition = camera.pos,
                    CarDirection = Vector3.Normalize(camera.dir),
                    CarUp = Vector3.Normalize(camera.up),
                    CarVisible = false,
                },
            };
        }

        /// <summary>
        /// A view from behind, above and slightly to the right of a point of the road.
        /// </summary>
        private static CaptureView BehindView(string name, Vector3 pos, Vector3 dir, Vector3 up,
            bool carVisible)
        {
            Vector3 right = Vector3.Cross(dir, Vector3.UnitZ);
            right = right.LengthSquared() < 0.0001f ? Vector3.UnitX : Vector3.Normalize(right);
            return new CaptureView
            {
                Name = name,
                Position = pos - dir * 18f + Vector3.UnitZ * 10f + right * 5f,
                Target = pos + dir * 6f,
                CarPosition = pos,
                CarDirection = dir,
                CarUp = up,
                CarVisible = carVisible,
            };
        }

        /// <summary>
        /// --chase-views: the car at the start and at 20, 50 and 80 % of the track (the points of BuildViews), drawn, at rest, seen
        /// by the game's own chase camera with the view distance 1; then the start descent held at 5000 and 4000 ms.
        /// </summary>
        private static List<CaptureView> BuildChaseViews()
        {
            List<CaptureView> result = new List<CaptureView>();
            Landscapes.Landscape landscape = RacingGameManager.Landscape;
            int pointCount = landscape.Track.Points.Count;

            Vector3 startPos = RacingGameManager.Player.CarPosition;
            Vector3 startDir = Vector3.Normalize(RacingGameManager.Player.CarDirection);
            Vector3 startUp = Vector3.Normalize(RacingGameManager.Player.CarUpVector);
            result.Add(ChaseView("chase-start", startPos, startDir, startUp, ChaseZoomInTime, 0, 0f));

            float[] percents = { 0.2f, 0.5f, 0.8f };
            foreach (float percent in percents)
            {
                Matrix m = landscape.GetTrackPositionMatrix(percent, out _, out _);
                // The segment and the percent inside it, as Track.GetTrackPositionMatrix(float, ...) computes them
                int segment = ((int)(percent * pointCount)) % pointCount;
                float segmentPercent = (percent - segment * (1.0f / pointCount)) / (1.0f / pointCount);
                result.Add(ChaseView("chase-sector-" + (int)Math.Round(percent * 100), m.Translation,
                    Vector3.Normalize(m.Forward), Vector3.Normalize(m.Up), ChaseZoomInTime, segment, segmentPercent));
            }

            result.Add(ChaseView("zoom-5000", startPos, startDir, startUp, 5000f, 0, 0f));
            result.Add(ChaseView("zoom-4000", startPos, startDir, startUp, 4000f, 0, 0f));
            return result;
        }

        private static CaptureView ChaseView(string name, Vector3 pos, Vector3 dir, Vector3 up, float zoomInTime,
            int segment, float segmentPercent)
        {
            return new CaptureView
            {
                Name = name,
                CarPosition = pos,
                CarDirection = dir,
                CarUp = up,
                CarVisible = true,
                Chase = true,
                ZoomInTime = zoomInTime,
                TrackSegment = segment,
                TrackSegmentPercent = segmentPercent,
            };
        }

        /// <summary>
        /// --chase-views: the camera of the saved frame (eye, forward and up of the inverse view matrix), the look-at point and the
        /// car frame the chase camera used, read right after the frame was rendered.
        /// </summary>
        private void RecordChaseView(RacingGameManager.Level level, CaptureView view)
        {
            var player = RacingGameManager.Player;
            Matrix inverse = Matrix.Invert(BaseGame.ViewMatrix);
            exportedViews.Add(new
            {
                name = view.Name,
                camera = new
                {
                    eye = ToArray(inverse.Translation),
                    forward = ToArray(inverse.Forward),
                    up = ToArray(inverse.Up),
                    lookAt = ToArray(player.CaptureViewLookAt),
                },
                cameraCar = new
                {
                    position = ToArray(player.CaptureCameraCarPosition),
                    up = ToArray(player.CaptureCameraCarUp),
                    direction = ToArray(player.CaptureCameraCarDirection),
                    speed = player.CaptureCameraSpeed,
                    maxSpeed = player.CaptureCameraMaxSpeed,
                    viewDistance = player.CaptureCameraViewDistance,
                    zoomInTime = player.CaptureCameraZoomInTime,
                },
                gameOver = player.GameOver,
                car = new
                {
                    position = ToArray(view.CarPosition),
                    direction = ToArray(view.CarDirection),
                    up = ToArray(view.CarUp),
                    visible = view.CarVisible,
                    trackSegment = view.TrackSegment,
                    trackSegmentPercent = view.TrackSegmentPercent,
                },
                files = new
                {
                    full = FileName(level, view, Variants[0]),
                    nopost = FileName(level, view, Variants[1]),
                },
            });
        }

        private static void PinCar(CaptureView view)
        {
            RacingGameManager.Player.SetCarPosition(
                view.CarPosition, view.CarDirection, view.CarUp);
            if (view.Chase)
            {
                // --chase-views: the track segment of the posed car, the held descent time and the view distance
                RacingGameManager.Player.SetCaptureTrackSegment(view.TrackSegment, view.TrackSegmentPercent);
                RacingGameManager.Player.CaptureZoomInTime = view.ZoomInTime;
                RacingGameManager.Player.CaptureViewDistance = 1f;
            }
        }

        private static string FileName(RacingGameManager.Level level, CaptureView view,
            string variant)
        {
            return level + "-" + view.Name + "-" + variant + ".png";
        }

        private static float[] ToArray(Vector3 v)
        {
            return new[] { v.X, v.Y, v.Z };
        }

        /// <summary>
        /// The generated track points and every placed object of the loaded level, so that the
        /// port can measure its own road and objects against them (scene.json).
        /// </summary>
        private static object BuildScene(RacingGameManager.Level level)
        {
            Landscapes.Landscape landscape = RacingGameManager.Landscape;

            List<object> points = new List<object>();
            foreach (Tracks.TrackVertex point in landscape.Track.Points)
                points.Add(new
                {
                    position = ToArray(point.pos),
                    right = ToArray(point.right),
                    up = ToArray(point.up),
                    direction = ToArray(point.dir),
                    roadWidth = point.roadWidth,
                });

            List<object> objects = new List<object>();
            foreach (Landscapes.Landscape.LandscapeObject obj in landscape.LandscapeObjects)
            {
                Matrix m = obj.Matrix;
                bool nearTrack = landscape.IsNearTrackObject(obj);
                objects.Add(new
                {
                    model = obj.ModelName,
                    // Membership of Landscape.nearTrackObjects, and the receiving rule of
                    // Landscape.UseShadow / Model.UseShadow, read from the runtime state
                    castsShadow = nearTrack,
                    receivesShadow = nearTrack && obj.ReceivesShadowIfNearTrack,
                    // Row vectors, as XNA stores them: right, up, backward, translation
                    matrix = new[]
                    {
                        m.M11, m.M12, m.M13, m.M14,
                        m.M21, m.M22, m.M23, m.M24,
                        m.M31, m.M32, m.M33, m.M34,
                        m.M41, m.M42, m.M43, m.M44,
                    },
                });
            }

            return new
            {
                name = level.ToString(),
                trackPoints = points,
                objects = objects,
            };
        }

        private void WriteSceneFile()
        {
            var document = new
            {
                schema = 1,
                source = "RacingGame (MonoGame) --capture-track-audit",
                coordinateSystem = "racinggame-z-up",
                seed = CaptureOptions.Seed,
                highDetail = BaseGame.HighDetail,
                tracks = exportedScenes,
            };

            File.WriteAllText(Path.Combine(CaptureOptions.OutputDirectory, "scene.json"),
                JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
        }

        private void WriteViewsFile()
        {
            var document = new
            {
                schema = 1,
                source = "RacingGame (MonoGame) --capture-track-audit",
                // X right, Y forward, Z up, 1 unit = 1 metre
                coordinateSystem = "racinggame-z-up",
                seed = CaptureOptions.Seed,
                width = BaseGame.Width,
                height = BaseGame.Height,
                fieldOfViewYDegrees = MathHelper.ToDegrees(BaseGame.FieldOfViewY),
                nearPlane = BaseGame.NearPlaneDistance,
                farPlane = BaseGame.FarPlaneDistance,
                // Direction towards the light
                lightDirection = ToArray(BaseGame.LightDirection),
                carNumber = RacingGameManager.currentCarNumber,
                carColor = new[]
                {
                    (int)RacingGameManager.CarColor.R,
                    (int)RacingGameManager.CarColor.G,
                    (int)RacingGameManager.CarColor.B,
                },
                variants = Variants,
                tracks = exportedTracks,
            };

            File.WriteAllText(Path.Combine(CaptureOptions.OutputDirectory, "views.json"),
                JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
