using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

partial class Actor : Viewport3D
{
    struct Vertex {
        public Point3D Rest;
        public int[] Bones;
        public float[] Weights;
    }
    readonly Vertex[] vertices;
    readonly int[] parents;
    readonly Point3D[] joints;
    readonly Matrix3D[] transforms;
    MeshGeometry3D[] meshes;
    readonly AxisAngleRotation3D yaw = new AxisAngleRotation3D(new Vector3D(0,1,0),0);
    static Point3D PointFrom(BinaryReader input) {
        return new Point3D(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
    }
    public static string FindModel() {
        var dir=new DirectoryInfo(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
        for(int up=0;up<4 && dir!=null;up++,dir=dir.Parent) {
            foreach(var rel in new[]{"model.bin",Path.Combine("model","model.bin")}) {
                var full=Path.Combine(dir.FullName,rel);
                if(File.Exists(full)) return full;
            }
        }
        throw new FileNotFoundException("找不到 model.bin。请把模型放在程序同目录的 model.bin，或放在 model\\model.bin。");
    }
    public Actor() {
        Camera = new OrthographicCamera(new Point3D(0,11,-40),new Vector3D(0,0,1),new Vector3D(0,1,0),18);
        var group = new Model3DGroup();
        group.Children.Add(new AmbientLight(Color.FromRgb(208,208,212)));
        group.Children.Add(new DirectionalLight(Colors.White,new Vector3D(.3,-.65,.7)));
        using(var input = new BinaryReader(File.OpenRead(FindModel()))) {
            int count = input.ReadInt32();
            parents = new int[count];
            joints = new Point3D[count];
            transforms = new Matrix3D[count];
            for(int i=0;i<count;i++) {
                parents[i]=input.ReadInt32();
                joints[i]=PointFrom(input);
            }
            int countV=input.ReadInt32(); vertices=new Vertex[countV];
            var uv=new PointCollection();
            for(int i=0;i<countV;i++) {
                vertices[i].Rest=PointFrom(input);
                uv.Add(new Point(input.ReadSingle(),input.ReadSingle()));
                int n=input.ReadInt32();
                vertices[i].Bones=new int[n];
                vertices[i].Weights=new float[n];
                for(int k=0;k<n;k++) {
                    vertices[i].Bones[k]=input.ReadInt32();
                    vertices[i].Weights[k]=input.ReadSingle();
                }
            }
            uv.Freeze();
#if LUCA_PREVIEW
        meshes=new MeshGeometry3D[2];
#else
        meshes=new MeshGeometry3D[input.ReadInt32()];
#endif
            for(int i=0;i<meshes.Length;i++) {
                var png=new BitmapImage();
                png.BeginInit();
                png.CacheOption=BitmapCacheOption.OnLoad;
                png.StreamSource=new MemoryStream(input.ReadBytes(input.ReadInt32()));
                png.EndInit();
                png.Freeze();
                var material=new DiffuseMaterial(new ImageBrush(png));
                material.Freeze();
                var faces=new Int32Collection();
                int size=input.ReadInt32();
                for(int j=0;j<size;j++) faces.Add(input.ReadInt32());
                faces.Freeze();
                meshes[i]=new MeshGeometry3D {TextureCoordinates=uv,TriangleIndices=faces};
                group.Children.Add(new GeometryModel3D(meshes[i],material){BackMaterial=material});
            }
        }
        var world=new Transform3DGroup();
        world.Children.Add(new ScaleTransform3D(-1,1,1));
        world.Children.Add(new RotateTransform3D(yaw));
        group.Transform=world;
        Children.Add(new ModelVisual3D { Content=group });
        Pose(0,0,0,0,0,0);
    }
    void Turn(int bone,double x,double y,double z) {
        var q=new Quaternion(new Vector3D(0,0,1),z)*new Quaternion(new Vector3D(0,1,0),y)*new Quaternion(new Vector3D(1,0,0),x);
        transforms[bone].RotateAt(q,joints[bone]);
    }
    public void Pose(double t,double wave,double nod,double drag,double gaze,double stretch,double pitch=0,double tilt=0,Motion action=Motion.Idle,double elapsed=0,double hop=-1,double wiggle=0) {
        bool jumping=hop>=0 && hop<1;
        double breath=Math.Sin(t*2);
        double swing=drag*Math.Sin(t*9);
        yaw.Angle=-7;
        for(int i=0;i<parents.Length;i++) transforms[i]=Matrix3D.Identity;
        Turn(11,1+breath,0,2*wave+4*swing);
        Turn(12,1,6*wave,0);
        Turn(15,4+2*breath+19*nod-10*stretch+pitch*22,-35*gaze+16*wave,4*breath-9*wave+7*swing+tilt*13);
        double hips=wiggle*.61*Math.Sin(t*3.65);
        if(wiggle>.001){
            double beat=t*3.65;
            Turn(11,0,13*wiggle*Math.Cos(beat),9*wiggle*Math.Sin(beat));
            Turn(12,3*wiggle*Math.Cos(beat*2),-7*wiggle*Math.Sin(beat),-4*wiggle*Math.Sin(beat-.7));
            Turn(15,3*wiggle*Math.Sin(2*beat),-11*wiggle*Math.Cos(beat-.5),-10*wiggle*Math.Sin(beat-.6));
        }
        Turn(19,6,0,30-76*wave-36*drag-118*stretch);
        Turn(20,14,0,-97*wave-15*stretch);
        Turn(21,45*wave,63*wave,20*wave*Math.Sin(10*t));
        Turn(46,4,-5,-28+2*breath+36*drag+118*stretch);
        Turn(47,17,0,-3+15*stretch);
        double weight=Hold(elapsed,0,Duration(action),.55);
        double extra=action==Motion.Cheer?1.5:action==Motion.Bounce?1.85:action==Motion.Dance?.9:0;
        var lens=(OrthographicCamera)Camera;
        if(jumping){weight=Hold(hop,0,1,.27);extra=2.25;}
        lens.Width=18*(1+extra*weight/22);
        lens.Position=new Point3D(0,11+extra*weight/2,-40);
        switch(action) {
            case Motion.Cry:
                Turn(11,weight*(-6+1.4*Math.Sin(19*elapsed)),0,0);
                Turn(15,weight*(-13+2*Math.Sin(elapsed*15)),0,weight*4*Math.Sin(elapsed*5));
                break;
            case Motion.Angry:
                Turn(11,-5*weight,0,5*weight*Math.Sin(8*elapsed));
                Turn(15,-6*weight,10*weight*Math.Sin(13*elapsed),-6*weight*Math.Sin(8*elapsed));
                break;
            case Motion.Sit:
                Turn(11,-9*weight,0,5*weight);
                Turn(15,(-8+5*Math.Sin(elapsed*3))*weight,7*weight,7*weight);
                break;
            case Motion.Dance:
            case Motion.Sway:
                Turn(11,0,0,9*weight*Math.Sin(elapsed*4));
                Turn(15,0,12*weight*Math.Cos(elapsed*4),-7*weight*Math.Sin(elapsed*4));
                break;
            case Motion.Bounce:
            case Motion.Cheer:
                Turn(15,weight*7,0,weight*6*Math.Sin(elapsed*3));
                break;
        }
        for(int i=0;i<parents.Length;i++)
            if(parents[i]>=0) transforms[i].Append(transforms[parents[i]]);
        double lift=.08*breath+.5*wave*Math.Abs(Math.Sin(5*t))+drag;
        bool moving=action!=Motion.Idle || drag>0;
        if(moving)lift+=Animate(action,elapsed,swing);
        if(jumping){
            double air=Math.Max(0,1-Math.Pow((hop-.49)/.31,2));
            double bend=Hold(hop,0,.28,.13)+Hold(hop,.71,1,.14);
            lift+=2.62*air;
            foreach(int side in new[]{-1,1}){
                Arm(side,new Vector3D(side*2,1.4,-.9),new Vector3D(side*.93,2,-.7),Hold(hop,.04,.96,.26));
                Leg(side,0,side*.22*air,bend*.66);
            }
            moving=true;
        }
        transforms[78]=transforms[77];transforms[83]=transforms[82];
        transforms[21]=transforms[20];transforms[48]=transforms[47];
        double floor=double.MaxValue;
        var points=new Point3DCollection(vertices.Length);
        foreach(var vertex in vertices) {
            var sum=new Point3D(0,lift,0);
            for(int j=0;j<vertex.Bones.Length;j++) {
                var p=transforms[vertex.Bones[j]].Transform(vertex.Rest);
                sum+=(Vector3D)p*vertex.Weights[j];
            }
            if(wiggle>.001)sum.X+=hips*Smooth((vertex.Rest.Y-3.3)/3.4);
            floor=Math.Min(floor,sum.Y);
            points.Add(sum);
        }
        if(moving) {
            for(int i=0;i<points.Count;i++) {
                var p=points[i];
                p.Y+=lift-floor;
                points[i]=p;
            }
        }
        points.Freeze();
        foreach(var mesh in meshes) mesh.Positions=points;
    }
}
