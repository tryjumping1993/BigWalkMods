using WinterWalk;

static void Check(bool ok,string msg)
{
    if (!ok) throw new Exception(msg);
}

// A constant plane at the given slope, with the equipment initially down the fall line.
static float Run(RideProfile p,float degrees,float v,float input,float powder,float dt)
{
    var state = new RideModel();
    float angle=degrees*MathF.PI/180, side=0;
    for (int i=0; i<MathF.Round(12/dt); i++)
    {
        state.Steer(p,0,v,input,dt);
        state.Step(p,ref v,ref side,9.81f*MathF.Sin(angle),0,MathF.Cos(angle),input,false,powder,dt);
        Check(float.IsFinite(v) && v>=0 && v<=40 && side==0,"unstable speed");
    }
    return v;
}

foreach (var p in new[]{RideProfile.Skis,RideProfile.Board})
{
    float coast=Run(p,20,5,0,0,.02f);
    Check(coast>15 && coast<30,"20 degree speed");
    Check(Run(p,20,5,1,0,.02f)>coast,"tuck");
    Check(Run(p,20,5,0,90,.02f)<coast,"powder");
    Check(Run(p,0,24,-1,0,.02f)==0,"brake");
    // a full brake holds a steep run's speed (the half-size island's Slalom and Downhill stand on 25 to 40 degrees)
    Check(Run(p,36,12,-1,0,.02f)<12,"edge brake on 36 degrees");
    Check(Run(p,30,12,-1,0,.02f)==0,"edge brake stops on 30 degrees");
    Check(MathF.Abs(coast-Run(p,20,5,0,0,.01f))<.1f,"step independence");
    var m=new RideModel();
    Check(m.Land(2,1)>m.Land(11,.4f),"landing reward");
    float v=18, side=5;
    for(int i=0;i<100;i++)
    {
        float before=v*v+side*side;
        m.Steer(p,i<50 ? .6f : -.6f,v,-1,.02f);
        m.Step(p,ref v,ref side,0,0,1,-1,false,0,.02f);
        Check(v*v+side*side<=before && MathF.Abs(m.Edge)<=1,"energy gain");
    }
    Check(m.Edge<-.9f && m.Recovery==0,"edge transition and recovery");
}
var ski=new RideModel(); var board=new RideModel();
Check(ski.Steer(RideProfile.Skis,.6f,20,0,.02f)>board.Steer(RideProfile.Board,.6f,20,0,.02f),"equipment feel");

// In the air. A rider who jumps the moment they land, all the way down a 38 degree plane (the jump's 4.1 m/s off the slope and 1.8 back
// up it, as SkiDriver's; a landing keeps what runs along the slope), ends no faster than one who rides it, give or take the snow's own
// friction, and never over the top speed; with gravity alone they passed 60 m/s. A Big Air flight (12 m/s off the lip, 0.7 s) is the
// same to within 0.2 m.
static float Hop(RideProfile p,float degrees,bool drag,float dt,out float longest)
{
    float a=degrees*MathF.PI/180, sin=MathF.Sin(a), cos=MathF.Cos(a), along=5; longest=0;
    for (float t=0; t<60;)
    {
        // (x down the hill and level, y up; the slope's own axes: d down it, n off it)
        float d=along-4.5f*MathF.Sin(.62f*a), n=4.5f*MathF.Cos(.62f*a);
        float vx=d*cos+n*sin, vy=-d*sin+n*cos, vz=0, off=0, air=0;
        do
        {
            RideModel.Fly(ref vx,ref vy,ref vz,drag ? .004f : 0,drag ? 40 : 1e9f,dt);
            off+=(vx*sin+vy*cos)*dt; air+=dt; t+=dt;
            Check(float.IsFinite(vx) && float.IsFinite(vy),"flight");
        } while (off>0);
        along=(vx*cos-vy*sin)*.995f; longest=MathF.Max(longest,air);
    }
    return along;
}
foreach (var p in new[]{RideProfile.Skis,RideProfile.Board})
{
    float ridden=Run(p,38,5,0,0,.02f);
    float hopped=Hop(p,38,true,.02f,out float air);
    Check(hopped<=40 && hopped<ridden+3 && air<1.3f,$"hopping down 38 degrees: {hopped:0.0} m/s against {ridden:0.0} ridden, {air:0.00} s in the air");
    Check(Hop(p,38,false,.02f,out _)>55,"the old flight was no faster");
    Check(MathF.Abs(hopped-Hop(p,38,true,.01f,out _))<.6f,"flight step independence");
}
{
    float x=0,y=0,vx=12*MathF.Cos(.35f),vy=12*MathF.Sin(.35f),vz=0,x0=0;
    float ux=vx,uy=vy,uz=0;
    for (int i=0;i<35;i++) { RideModel.Fly(ref vx,ref vy,ref vz,.004f,40,.02f); x+=vx*.02f; y+=vy*.02f; RideModel.Fly(ref ux,ref uy,ref uz,0,1e9f,.02f); x0+=ux*.02f; }
    Check(x0-x<.2f && x0-x>0,$"a Big Air flight is {x0-x:0.00} m shorter");
    vx=0; vy=0; vz=0; for (int i=0;i<1500;i++) RideModel.Fly(ref vx,ref vy,ref vz,.004f,40,.02f);
    Check(vy<=-39.9f && vy>=-40,"a long fall is held to the top speed");
}
Console.WriteLine("Ride model tests passed");
Boughs.Run(args);
IceTests.Run(args.Length > 0 && args[0] == "ice");
Discs.Run(args.Length > 0 && args[0] == "disc");
