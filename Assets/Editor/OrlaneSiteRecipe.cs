using System;
using UnityEngine;
[Serializable] public class OrlaneSiteRecipe {
    [Serializable] public class Point {public float x,y,z;public Vector3 Vector=>new Vector3(x,y,z);}
    [Serializable] public class Track {public string id;public float width;public Point[] points;}
    [Serializable] public class Fence {public string id;public float[] start,end;public int segments;}
    [Serializable] public class Garden {public string id;public float centerX,firstZ,rowSpacing,bedWidth,bedDepth;public int rows,plantsPerRow;}
    [Serializable] public class Prop {public string id,asset,anchor,room;public float height;public float[] position;}
    [Serializable] public class Budgets {public int maxSourceTriangles,maxBuildBytes;public float minimumReachableRoomFraction;public bool requireBrowser;}
    public string siteId;public Track[] tracks;public Fence[] fences;public Garden[] gardens;public Prop[] props;public Budgets budgets;
    public static Vector3 V(float[] a)=>new Vector3(a[0],a[1],a[2]);
}
