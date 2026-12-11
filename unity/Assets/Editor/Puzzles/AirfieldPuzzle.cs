// The Airfield (a scenery pack): the planes' strip by the bridge (the user, 2026-11-29: planes "available near the
// bridge at an airstrip the players can unlock in the currently designed manner (just closer to the beginning of the
// mod)", "a plane with a back propeller ... a two-seat compartment design and it just flies", and "you can't currently
// see other players flying around").
//
// On the ground the island levels for it (WinterIsleAirport: the strip, its apron and the hangar's ground; build
// WinterIsle first): the strip's markings and edge lights, a hangar of three bays whose doors ("Airport Gates") open when
// the airport tower's five plinths hold gourds (The Tree builds the tower, first in its list), a windsock, and five
// two-seat pushers: three in the hangar, two on the apron for anyone at any time. Each plane is
// "Planes/Plane Stand N/Model" (its propeller "Propeller", its seats "Seat Front" and "Seat Back", the game's own
// PuzzleSeats, clicked to sit). Winter Walk's PlaneDriver flies the plane whose front seat this PC's player sits in, and
// "Plane Control" (PlaneControl.cs) carries every plane's pose to every PC.
using System.Collections.Generic;
using Bwm;
using UnityEngine;

public sealed class AirfieldPuzzle : PuzzleDef
{
    public override string Name => "Airfield";
    public override int PuzzleType => 2;
    public override Vector2 Footprint => new Vector2(6f, 6f);
    public override Vector2? FixedSite => WinterIsleAirport.Runway;

    public const int Planes = 5;

    public override void Build(PuzzleBuilder b)
    {
        Vector3 root = b.Root.transform.position;
        Vector3 Pt(float u, float v, float y) { Vector2 w = WinterIsleAirport.At(u, v); return new Vector3(w.x - root.x, WinterIsleAirport.Level + y - root.y, w.y - root.z); }
        float yawAlong = WinterIsleAirport.Heading, yawAcross = WinterIsleAirport.Heading + 90f, yawToStrip = WinterIsleAirport.Heading - 90f;
        float L = WinterIsleAirport.RunwayHalfLength, HW = WinterIsleAirport.RunwayHalfWidth;
        var mb = new MeshBuilder();      // buildings (take snow): since 2026-12-11 their colliders only, drawn by 'look'
        var look = new MeshBuilder();
        var marks = new MeshBuilder();   // the strip's markings (bare)
        var glow = new MeshBuilder();
        Material snowy = IsleKit.Snowy(b), bare = IsleKit.Bare(b);
        Color Dark = WinterIsleAirport.Dark, Red = WinterIsleAirport.Red, Green = WinterIsleAirport.Green, Gold = WinterIsleAirport.Gold;
        Color Steel = WinterIsleAirport.Steel, Cream = WinterIsleAirport.Cream;

        // ---- the strip: threshold bars at both ends, a dashed centre line, lights along both edges ----
        foreach (int end in new[] { -1, 1 })
        {
            for (int k = 0; k < 6; k++)
                Kit.AddBox(marks, Pt(end * (L - 7f), -11.25f + k * 4.5f, 0.02f), new Vector3(1.6f, 0.04f, 10f), Dark, yawAlong);
            for (float v = -HW; v <= HW + 0.1f; v += 3.75f)      // green lights across the ends
                Kit.AddGlow(glow, Pt(end * (L + 1.5f), v, 0.35f), new Vector3(0.35f, 0.25f, 0.35f), yawAlong, new Color(0.25f, 1f, 0.35f), v * 0.07f);
        }
        for (float u = -L + 25f; u <= L - 25f; u += 25f)
            Kit.AddBox(marks, Pt(u, 0f, 0.02f), new Vector3(0.8f, 0.04f, 11f), Dark, yawAlong);
        for (float u = -L; u <= L + 0.1f; u += 19f)
            foreach (int side in new[] { -1, 1 })
            {
                Kit.AddBox(mb, Pt(u, side * (HW + 1f), 0f), new Vector3(0.14f, 0.5f, 0.14f), Dark, yawAlong);
                Shapes.Cyl(look, Pt(u, side * (HW + 1f), -0.2f), Pt(u, side * (HW + 1f), 0.47f), 0.06f, 0.05f, Dark, 8);
                Shapes.Cyl(look, Pt(u, side * (HW + 1f), 0.47f), Pt(u, side * (HW + 1f), 0.5f), 0.12f, 0.12f, Dark, 8);
                Kit.AddGlow(glow, Pt(u, side * (HW + 1f), 0.6f), new Vector3(0.3f, 0.22f, 0.3f), yawAlong, new Color(1f, 0.9f, 0.6f), u * 0.013f);
            }

        // ---- the hangar: three bays, its doors facing the strip ----
        float HU = WinterIsleAirport.HangarU, HV = WinterIsleAirport.HangarV, HalfW = WinterIsleAirport.HangarHalfW, HalfD = WinterIsleAirport.HangarHalfD;
        const float Wall = 6.5f, Ridge = 10f, DoorTop = 5.6f;
        Color wall = new Color(0.5f, 0.24f, 0.18f), roof = new Color(0.32f, 0.34f, 0.36f);
        float front = HV - HalfD, back = HV + HalfD;      // (the front, with the doors, faces the strip: lower v)
        Kit.AddBox(mb, Pt(HU, back - 0.25f, 0f), new Vector3(HalfW * 2f, Wall, 0.5f), wall, yawAcross);                   // the back wall
        foreach (int side in new[] { -1, 1 })
            Kit.AddBox(mb, Pt(HU + side * (HalfW - 0.25f), HV, 0f), new Vector3(HalfD * 2f, Wall, 0.5f), wall, yawAlong);  // side walls
        Kit.AddBox(mb, Pt(HU, front + 0.25f, DoorTop), new Vector3(HalfW * 2f, Wall - DoorTop, 0.5f), wall * 0.9f, yawAcross);      // over the doors
        foreach (int side in new[] { -1, 1 })
            Kit.AddBox(mb, Pt(HU + side * (HalfW - 0.8f), front + 0.25f, 0f), new Vector3(1.6f, DoorTop, 0.6f), wall * 0.85f, yawAcross);      // the door posts
        {
            float run = HalfW + 0.8f, rise = Ridge - Wall, slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 eave = Pt(HU + side * (HalfW + 0.8f), HV, Wall), ridge = Pt(HU, HV, Ridge);
                Vector3 mid = (eave + ridge) * 0.5f;
                Quaternion turn = Quaternion.Euler(0f, yawAcross, 0f) * Quaternion.Euler(0f, 0f, side * slope);
                Vector3 rr = turn * Vector3.right, uu = turn * Vector3.up, ff = turn * Vector3.forward;
                float halfSlope = Mathf.Sqrt(run * run + rise * rise) * 0.5f, halfDepth = HalfD + 1.0f;
                Vector3[] c = { mid - rr * halfSlope - ff * halfDepth, mid + rr * halfSlope - ff * halfDepth, mid + rr * halfSlope + ff * halfDepth, mid - rr * halfSlope + ff * halfDepth };
                Vector3 up = uu * 0.25f;
                mb.Quad(c[0] + up, c[1] + up, c[2] + up, c[3] + up, roof);
                mb.Quad(c[0], c[3], c[2], c[1], roof);
                for (int i = 0; i < 4; i++) mb.Quad(c[i], c[(i + 1) % 4], c[(i + 1) % 4] + up, c[i] + up, roof);
            }
            foreach (float v in new[] { front + 0.25f, back - 0.25f })
            {
                Vector3 l = Pt(HU - HalfW, v, Wall), rgt = Pt(HU + HalfW, v, Wall), top = Pt(HU, v, Ridge);
                mb.Tri(l, top, rgt, wall); mb.Tri(l, rgt, top, wall);
            }
            Kit.AddBox(mb, Pt(HU, front - 0.4f, DoorTop + 0.15f), new Vector3(9f, 0.9f, 0.12f), Green, yawAcross);      // a sign over the doors
            for (int k = 0; k < 6; k++) Kit.AddBox(mb, Pt(HU - 3.1f + k * 1.24f, front - 0.48f, DoorTop + 0.35f), new Vector3(0.6f, 0.6f, 0.05f), Gold, yawAcross);
        }
        // (2026-12-11: drawn by Buildings.Hangar; the blocks above stay as its collider)
        Buildings.Hangar(look, glow, Pt, HU, HV, HalfW, HalfD, Wall, Ridge, DoorTop, wall, roof, Green, Gold);
        Piece hangar = b.MeshPiece("Airfield Hangar", look.ToMesh(), snowy, false);
        hangar.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Airfield Hangar Collider", mb.ToMesh());
        {
            var doors = new MeshBuilder();
            float span = (HalfW - 1.6f) * 2f;
            for (int k = 0; k < 6; k++)
            {
                float u = HU - HalfW + 1.6f + (k + 0.5f) * span / 6f;
                Kit.AddBox(doors, Pt(u, front + 0.6f, 0f), new Vector3(span / 6f - 0.08f, DoorTop - 0.05f, 0.3f), k % 2 == 0 ? Steel : Steel * 0.9f, yawAcross);
                Kit.AddBox(doors, Pt(u, front + 0.42f, 2.6f), new Vector3(2.0f, 2.0f, 0.04f), Red, yawAcross);      // a wreath-red panel on each
            }
            var doorLook = new MeshBuilder();
            Buildings.HangarDoors(doorLook, Pt, HU, front, HalfW, DoorTop, Steel);
            Piece gates = b.MeshPiece("Airport Gates", doorLook.ToMesh(), bare, false);
            gates.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Airport Gates Collider", doors.ToMesh());
        }
        Kit.LightString(b, "Airfield Hangar Lights", new List<Vector3> { Pt(HU - HalfW, front - 0.6f, Wall + 0.2f), Pt(HU, front - 0.6f, Ridge + 0.1f), Pt(HU + HalfW, front - 0.6f, Wall + 0.2f) }, 0.3f, 0.45f, false, false, 921);
        for (int k = -1; k <= 1; k++)      // night lamps over the doors and inside (Winter Walk's RoomLights; "Night": lit as far as it is night)
        {
            var lamp = new GameObject("Room Light Night Airfield " + (k + 2) + " FFCB8C 9.0 1.3");
            lamp.transform.SetParent(b.Root.transform, false);
            lamp.transform.localPosition = Pt(HU + k * 13f, front + 3f, DoorTop - 0.6f);
        }

        // ---- a windsock across the strip from the hangar ----
        {
            var t = new MeshBuilder();
            Vector3 sock = Pt(70f, -HW - 10f, 0f);
            Kit.AddBox(t, sock, new Vector3(0.18f, 6f, 0.18f), Steel, 0f);
            for (int k = 0; k < 5; k++)
            {
                Vector2 dir = new Vector2(0.707f, -0.707f) * (0.6f + k * 0.7f);
                Kit.AddBox(t, sock + new Vector3(dir.x, 5.4f - k * 0.08f, dir.y), new Vector3(0.7f - k * 0.1f, 0.7f - k * 0.1f, 0.72f), k % 2 == 0 ? new Color(0.95f, 0.45f, 0.1f) : Cream, 135f);
            }
            var sockLook = new MeshBuilder();
            Buildings.Windsock(sockLook, sock, new Vector3(0.707f, 0f, -0.707f), Steel, new Color(0.95f, 0.45f, 0.1f), Cream);
            Piece windsock = b.MeshPiece("Airfield Windsock", sockLook.ToMesh(), snowy, false);
            windsock.Go.AddComponent<MeshCollider>().sharedMesh = b.SaveMesh("Airfield Windsock Collider", t.ToMesh());
        }

        // ---- the planes ----
        var planes = new GameObject("Planes");
        planes.transform.SetParent(b.Root.transform, false);
        Material planeMat = b.ShaderMaterial("BWM/Snowy", "Plane", m => m.SetFloat("_SnowLine", 0.85f));
        Color Blue = WinterIsleAirport.Blue;
        var schemes = new[] { (Red, Cream, Gold), (Green, Red, Gold), (Cream, Red, Green), (Blue, Cream, Red), (Red, Gold, Cream) };
        int stands = 0;
        void Stand(Vector3 localFoot, float yaw)
        {
            var (hull, wings, trim) = schemes[stands % schemes.Length];
            // (2026-12-10: the drawn model is Vehicles.Plane; the old blocky one, AddPusher, stays as its collider, so where a
            // player stands, climbs and clicks is as it was)
            var body = new MeshBuilder(); var prop = new MeshBuilder(); var solid = new MeshBuilder(); var oldProp = new MeshBuilder();
            WinterIsleAirport.AddPusher(solid, oldProp, hull, wings, trim);
            Vehicles.Plane(body, prop, hull, wings, trim);
            Mesh bodyMesh = b.SaveMesh("Plane " + (stands + 1), body.ToMesh()), propMesh = b.SaveMesh("Plane Propeller " + (stands + 1), prop.ToMesh());
            Mesh solidMesh = b.SaveMesh("Plane Collider " + (stands + 1), solid.ToMesh());
            var stand = new GameObject("Plane Stand " + (stands + 1));
            stand.transform.SetParent(planes.transform, false);
            stand.transform.localPosition = localFoot;
            stand.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var model = new GameObject("Model");
            model.transform.SetParent(stand.transform, false);
            model.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            model.AddComponent<MeshRenderer>().sharedMaterial = planeMat;
            model.AddComponent<MeshCollider>().sharedMesh = solidMesh;
            var propeller = new GameObject("Propeller");
            propeller.transform.SetParent(model.transform, false);
            propeller.transform.localPosition = WinterIsleAirport.PropellerAt;
            propeller.AddComponent<MeshFilter>().sharedMesh = propMesh;
            propeller.AddComponent<MeshRenderer>().sharedMaterial = planeMat;
            foreach (var (seatName, at) in new[] { ("Seat Front", WinterIsleAirport.FrontSeat), ("Seat Back", WinterIsleAirport.BackSeat) })
            {
                var seat = new Piece(new GameObject(seatName));
                seat.Transform.SetParent(model.transform, false);
                seat.Transform.localPosition = at;
                b.AddScript(seat, "PuzzleSeat");
                seat.Set("PuzzleSeat", "pose", 0);
                Kit.SeatClick(seat, 1.0f, 0.8f);
                seat.Set("PuzzleSeat", "seatOffset", new Vector3(0f, Kit.SeatUp, 0f));
            }
            // the radios (2026-11-29): marks for Winter Walk's copies of the game's fixed radio (Radios); the pilot's on the nose behind
            // the windscreen (PlaneDriver holds the course while the pilot talks on it: they steer by looking), the
            // passenger's on the pod's rim between the seats. Both face their seat
            foreach (var (which, at) in new[] { ("Front", new Vector3(0f, 1.18f, 2.12f)), ("Back", new Vector3(0.36f, 1.15f, 0.72f)) })
            {
                var radio = new GameObject("Fixed Radio Plane " + (stands + 1) + " " + which);
                radio.transform.SetParent(model.transform, false);
                radio.transform.localPosition = at;
                radio.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (stands == 3) Preview.CloseUps(model, "Plane");      // (one on the apron: the hangar's walls are round the others)
            stands++;
        }
        for (int k = -1; k <= 1; k++) Stand(Pt(HU + k * 13f, HV - 0.5f, 0f), yawToStrip);      // in the hangar, noses to the doors
        foreach (float u in new[] { 24f, 38f }) Stand(Pt(u, 30f, 0f), yawToStrip);            // on the apron, noses to the strip

        var control = new Piece(new GameObject("Plane Control"));
        control.Transform.SetParent(b.Root.transform, false);
        b.AddCustomScript(control, "PlaneControl");

        b.MeshPiece("Airfield Marks", marks.ToMesh(), bare, false);
        b.MeshPiece("Airfield Lamps", glow.ToMesh(), b.ShaderMaterial("BWM/FairyLight", "Lantern Glow", m => { m.SetFloat("_Twinkle", 0.12f); m.SetFloat("_Glow", 2.2f); m.SetFloat("_Speed", 3.1f); }), false);
        Kit.CabinCloseUps(b);      // (sample houses, rendered and taken away again: only with BWM_CLOSEUPS set)
        // the hangar from outside and in, lifted clear of the editor's map (only with BWM_CLOSEUPS set)
        if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("BWM_CLOSEUPS")))
        {
            Vector3 was = b.Root.transform.position, lift = Vector3.up * 400f;
            b.Root.transform.position = was + lift;
            Vector3 Lift(Vector3 p) => b.Root.transform.TransformPoint(p);
            Preview.Shot("Hangar-front", Lift(Pt(HU + 14f, HV - 38f, 9f)), Lift(Pt(HU, HV, 4f)), 55f);
            Preview.Shot("Hangar-side", Lift(Pt(HU - 40f, HV - 22f, 14f)), Lift(Pt(HU, HV, 4f)), 55f);
            Preview.Shot("Hangar-back", Lift(Pt(HU + 30f, HV + 34f, 12f)), Lift(Pt(HU, HV, 4f)), 55f);
            Preview.Shot("Hangar-inside", Lift(Pt(HU + 9f, HV - 5.5f, 3.2f)), Lift(Pt(HU - 8f, HV + 7f, 2.5f)), 80f, Lift(Pt(HU, HV, 6f)));
            Preview.Shot("Hangar-door", Lift(Pt(HU - 6f, HV - 13f, 3f)), Lift(Pt(HU - 6f, HV - 7f, 3f)), 60f);
            b.Root.transform.position = was;
        }
        Debug.Log("[BWM] Airfield: strip at " + Sdk.F(WinterIsleAirport.Runway.x) + ", " + Sdk.F(WinterIsleAirport.Runway.y) + " heading " + WinterIsleAirport.Heading + ", " + stands + " planes (three in the hangar, two on the apron)");
    }
}
