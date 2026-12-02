using System.Collections.Generic;
using UnityEngine;
// Fixed inspection camera positions; no teleport of the actual NavMesh agent.
public static class FarmInspectionViews {
    public static void Configure(FarmLab lab,DetailedFarmBuild.Data d,Terrain terrain){
        var positions=new List<Vector3>();var targets=new List<Vector3>();var names=new List<string>();
        void Add(string name,Vector3 p,Vector3 t){names.Add(name);positions.Add(p);targets.Add(t);}
        float x=d.houseWidth*.5f,z=d.houseDepth*.5f,f=d.houseFloor;
        Vector3 center=new Vector3(x,f+1.2f,z);
        Vector3 GroundView(float a,float b)=>new Vector3(a,FarmTerrainTools.Ground(terrain,a,b)+1.65f,b);
        Add("North elevation",GroundView(x,-5),center);
        Add("East elevation",GroundView(d.houseWidth+4.5f,z),center);
        Add("South elevation",GroundView(x,d.houseDepth+4.5f),center);
        Add("West elevation",GroundView(-4.5f,z),center);
        Add("Roof exterior",new Vector3(x+4,f+8,z-5),new Vector3(x,f+3.4f,z));
        foreach(var room in d.rooms){
            Vector3 p=new Vector3(room.point[0],f+1.58f,room.point[2]);
            // View both room halves; review camera intersections visually; position is a design approach point.
            Add(room.name+" north",p,p+new Vector3(0,-.45f,-1));
            Add(room.name+" south",p,p+new Vector3(0,-.45f,1));
            Add(room.name+" east",p,p+new Vector3(1,-.25f,0));
            Add(room.name+" west",p,p+new Vector3(-1,-.25f,0));
            if(room.name=="common")Add("Main roof underside",p,p+new Vector3(0,1,.1f));
        }
        Add("Barn exterior",GroundView(-10.4f,2.4f),new Vector3(-10.4f,1.8f,12.8f));
        // Barn interior remains a reconstructed inspection point, not evidence of a reachable route.
        Add("Barn interior",new Vector3(-10.4f,1.9f,12.9f),new Vector3(-10.4f,1.0f,16f));
        Add("Farmyard and garden",new Vector3(-3,7,22),new Vector3(-2,0,11));
        lab.auditPositions=positions.ToArray();lab.auditTargets=targets.ToArray();lab.auditNames=names.ToArray();
    }
}
