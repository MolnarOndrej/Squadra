using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The one delivery at the base that can be followed with the eye: a yellow container comes in on the back of a shuttle,
    /// and while that stands on its pad a porter drone carries the container over to a building site's stock and brings the
    /// empty one of the last visit back. Everything follows the shuttle's own clock through <see cref="PorterRound"/>, so
    /// the two can never fall out of step.
    /// </summary>
    public sealed class BaseDelivery : MonoBehaviour
    {
        // In the drone's model, the plate it carries as a builder.
        const string Plate = "Part";
        const float BobSpeed = 1.6f;
        const float BobHeight = 0.012f;

        [SerializeField] BaseShuttle shuttle;
        [Tooltip("The dock of the place that gets the containers.")]
        [SerializeField] Transform stock;
        [Tooltip("Its origin in the middle of its underside, its long side along Z.")]
        [SerializeField] GameObject container;
        [Tooltip("The drone's model, its front along Z.")]
        [SerializeField] GameObject porter;

        [Header("The containers")]
        [Tooltip("On the shuttle's back, seen from the shuttle.")]
        [SerializeField] Vector3 back = new Vector3(0f, 0.198f, -0.02f);
        [Tooltip("The two places in the stock, seen from its dock, used in turn.")]
        [SerializeField] Vector3 firstPlace = new Vector3(-0.33f, 0.034f, -1.2f);
        [SerializeField] Vector3 secondPlace = new Vector3(-0.33f, 0.034f, -1.07f);
        [Tooltip("Degrees, clockwise seen from above, from the scene's Z.")]
        [SerializeField] float stockHeading = 90f;

        [Header("The porter")]
        [Tooltip("Its size against that of the drones on the building sites.")]
        [Min(0.1f)]
        [SerializeField] float size = 1.3f;
        [Tooltip("Where it waits, seen from the shuttle's pad.")]
        [SerializeField] Vector3 perch = new Vector3(-0.8f, 0.5f, -0.55f);
        [SerializeField] float perchHeading = 120f;
        [Tooltip("Its middle over the underside of the container it holds.")]
        [Min(0f)]
        [SerializeField] float hang = 0.18f;
        [Tooltip("How high its way arches.")]
        [Min(0f)]
        [SerializeField] float arch = 1.3f;
        [Tooltip("To where its way swings out before the stock, round the pylon beside it.")]
        [SerializeField] Vector3 swing = new Vector3(-0.8f, 0f, -1.2f);
        [Tooltip("Seconds for the way over, and as many back.")]
        [Min(1f)]
        [SerializeField] float carrySeconds = 7f;
        [Tooltip("Degrees it leans into setting off and braking.")]
        [Range(0f, 40f)]
        [SerializeField] float lean = 12f;

        readonly Transform[] containers = new Transform[2];
        readonly bool[] shown = { true, true };
        PorterPlan plan;
        PorterRound round;
        Transform drone;
        double before;
        int visit;
        int met = -1;

        void Awake()
        {
            if (shuttle == null || stock == null || container == null || porter == null)
            {
                Debug.LogError("Squadra: the base's delivery lacks its shuttle, its stock or a model. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            // No shuttle, no containers and no porter.
            if (shuttle.StaysAway)
            {
                enabled = false;
                return;
            }

            // Its shuttle still stands on its pad, as in the scene.
            plan = new PorterPlan
            {
                Perch = Point(shuttle.transform.position + perch),
                PerchHeading = perchHeading,
                FirstPlace = Point(stock.position + firstPlace),
                SecondPlace = Point(stock.position + secondPlace),
                StockHeading = stockHeading,
                Arch = arch,
                Swing = Point(swing),
                Hang = hang,
                CarrySeconds = carrySeconds,
            };
            round = new PorterRound(plan);
            for (int i = 0; i < containers.Length; i++) containers[i] = Instantiate(container, transform).transform;
            drone = Instantiate(porter, transform).transform;
            drone.localScale = Vector3.one * size;
            Transform plate = drone.Find(Plate);
            if (plate != null) plate.gameObject.SetActive(false);
        }

        // After the shuttle has moved.
        void LateUpdate()
        {
            double seconds = shuttle.Seconds;
            if (seconds < before) visit++;
            before = seconds;
            ShuttleState state = shuttle.Round.At(seconds, out _);
            Transform lands = shuttle.transform;
            if (state == ShuttleState.Standing && met != visit)
            {
                // It stands still until the porter is done.
                met = visit;
                plan.Shuttle = Point(lands.TransformPoint(back));
                plan.ShuttleHeading = lands.eulerAngles.y;
            }

            PorterPose flies = round.At(seconds - shuttle.Round.LandsAt, visit, out CargoPose full, out CargoPose empty);
            bool inSight = state != ShuttleState.Away;
            Put(visit & 1, full, lands, inSight);
            Put(1 - (visit & 1), empty, lands, inSight);

            Vector3 push = Point(flies.Push);
            Quaternion leans = Quaternion.AngleAxis(lean * push.magnitude, Vector3.Cross(Vector3.up, push));
            float bob = Mathf.Sin(Time.unscaledTime * BobSpeed) * BobHeight * flies.Idle;
            drone.SetPositionAndRotation(Point(flies.Position) + Vector3.up * bob, leans * Quaternion.Euler(0f, flies.Heading, 0f));
        }

        void Put(int number, CargoPose cargo, Transform lands, bool inSight)
        {
            Transform which = containers[number];
            bool show = inSight || !cargo.Aboard;
            if (show != shown[number])
            {
                shown[number] = show;
                which.gameObject.SetActive(show);
            }

            if (cargo.Aboard)
            {
                which.SetPositionAndRotation(lands.TransformPoint(back), lands.rotation * Quaternion.Euler(0f, cargo.Heading - plan.ShuttleHeading, 0f));
                // It comes out of the same speck far away.
                which.localScale = lands.localScale;
                return;
            }

            which.SetPositionAndRotation(Point(cargo.Position), Quaternion.Euler(0f, cargo.Heading, 0f));
            which.localScale = Vector3.one;
        }

        static Vector3 Point(System.Numerics.Vector3 point) => new Vector3(point.X, point.Y, point.Z);

        static System.Numerics.Vector3 Point(Vector3 point) => new System.Numerics.Vector3(point.x, point.y, point.z);
    }
}
