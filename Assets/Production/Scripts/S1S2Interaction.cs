using System;
using UnityEngine;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(200)]
    public sealed class S1S2Interaction : MonoBehaviour
    {
        [Serializable] public sealed class Stop { public string name; public Vector3 position; }
        public EditableBoundary boundary;
        public S1Gates gates;
        public Transform butterfly;
        public string[] contactWallIds = new string[3];
        public string[] explorationWallIds = Array.Empty<string>();
        public string[] corridorWallIds = Array.Empty<string>();
        public string d4OpeningId, tvWallId;
        public Stop[] flightStops = Array.Empty<Stop>();
        public ButterflyDoorGate[] doors = Array.Empty<ButterflyDoorGate>();
        [Min(0.05f)] public float speed = 0.65f;
        [Min(0.3f)] public float maximumLead = 1.5f;
        public float hoverAmplitude = 0.045f, hoverFrequency = 1.1f;
        public int Contacts { get; private set; }
        [Tooltip("Play 時只點亮引導中的門。D1～D3 依網格推進，穿過 D4 才點亮 D5。")]
        public bool sequentialDoorLights=true;
        public int LitDoor => sequentialDoorLights ? (InCorridor ? 5 : Mathf.Clamp(Contacts+1,1,4)) : 0;
        public bool InCorridor { get; private set; }
        public bool TVTriggered { get; private set; }
        public int GuideIndex { get; private set; }
        public bool IsTravelling { get; private set; }
        Vector3 flight;
        bool initialized;
        Vector3? d2ReturnPoint;
        void OnEnable()
        {
            d2ReturnPoint = null;
            Contacts = GuideIndex = 0; InCorridor = TVTriggered = initialized = false;
            if (boundary) { boundary.automaticShrinkOnApproach = false; boundary.ResetSteps(); boundary.DoorCrossed += Crossed; }
            SetPhase(false);
        }
        void OnDisable() { IsTravelling = false; if (boundary) boundary.DoorCrossed -= Crossed; }
        void SetPhase(bool corridor)
        {
            if (!boundary || !gates) return;
            foreach (var w in boundary.walls)
                w.active = Array.IndexOf(corridor ? corridorWallIds : explorationWallIds, w.id) >= 0;
            foreach (var w in boundary.walls) if (w.openings.Exists(d => d.id == d4OpeningId)) w.active = Contacts >= 3 && !corridor;
            gates.gates[0].gameObject.SetActive(Contacts < 3 && !corridor);
            gates.gates[1].gameObject.SetActive(Contacts < 3 && !corridor);
            gates.gates[2].gameObject.SetActive(!corridor);
            gates.gates[3].gameObject.SetActive(Contacts >= 3 || corridor);
            gates.Apply();
        }
        void Crossed(string id)
        {
            if (id != d4OpeningId || Contacts < 3 || InCorridor) return;
            if (doors.Length<=3 || !doors[3] || !doors[3].IsOpen) return;
            InCorridor = true; GuideIndex = Mathf.Min(4, flightStops.Length - 1); SetPhase(true);
        }
        void Update()
        {
            int previousContacts = Contacts;
            IsTravelling = false;
            if (!boundary || !boundary.headset) return;
            Vector3 head = boundary.transform.InverseTransformPoint(boundary.headset.position);
            if (!boundary.HiddenStepPending && boundary.CompletedSteps >= Contacts)
            {
                if (!InCorridor && Contacts < contactWallIds.Length)
                {
                    var wall = boundary.walls.Find(w => w.id == contactWallIds[Contacts]);
                    if (wall != null && boundary.DistanceToSolid(wall, head, boundary.CompletedSteps) <= boundary.revealDistance && boundary.QueueHiddenStep())
                    { Contacts++; GuideIndex = Mathf.Min(Contacts, flightStops.Length - 1); if (Contacts == 3) SetPhase(false); }
                }
                else if (InCorridor && !TVTriggered)
                {
                    var wall = boundary.walls.Find(w => w.id == tvWallId);
                    if (wall != null && boundary.DistanceToSolid(wall, head, boundary.CompletedSteps) <= boundary.revealDistance && boundary.QueueHiddenStep()) TVTriggered = true;
                }
            }
            if (!butterfly || flightStops.Length == 0) return;
            Vector3 target = flightStops[Mathf.Clamp(GuideIndex,0,flightStops.Length-1)].position;
            if (GuideIndex >= 0 && GuideIndex < doors.Length && doors[GuideIndex] && !doors[GuideIndex].IsOpen && doors[GuideIndex].approachPoint)
                target = transform.InverseTransformPoint(doors[GuideIndex].approachPoint.position);
            if (!initialized) { flight = transform.InverseTransformPoint(boundary.headset.position); flight.y = target.y; initialized = true; }
            Vector3 participant = transform.InverseTransformPoint(boundary.headset.position);
            float Distance(Vector3 a, Vector3 b) { a.y=b.y=0f; return Vector3.Distance(a,b); }
            // The south edge can be farther from the authored D2 stop than the lead limit.
            // Rejoin the viewer once on the D3 side before resuming normal pacing.
            if (previousContacts == 1 && Contacts == 2 && Distance(flight,participant) >= maximumLead)
            {
                Vector3 eye = participant;
                eye.y = target.y;
                d2ReturnPoint = Vector3.MoveTowards(eye, target, maximumLead * .6f);
            }
            if (d2ReturnPoint.HasValue)
            {
                if (Contacts != 2 || Distance(flight,d2ReturnPoint.Value) < .05f ||
                    Distance(participant,target) < Distance(participant,d2ReturnPoint.Value))
                    d2ReturnPoint = null;
                else target = d2ReturnPoint.Value;
            }
            Vector3 beforeFlight = flight;
            if (d2ReturnPoint.HasValue || Distance(flight,participant) < maximumLead || Distance(target,participant) < Distance(flight,participant))
                flight = Vector3.MoveTowards(flight,target,speed*Time.deltaTime);
            IsTravelling = (flight-beforeFlight).sqrMagnitude > 0.00000001f;
            Vector3 move = target-flight; move.y=0;
            if(move.sqrMagnitude>0.0001f) butterfly.rotation=transform.rotation*Quaternion.LookRotation(move);
            butterfly.position=transform.TransformPoint(flight+Vector3.up*(Mathf.Sin(Time.time*hoverFrequency*Mathf.PI*2)*hoverAmplitude));
        }
    }
}
