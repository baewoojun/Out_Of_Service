using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace OutOfService.Editor
{
    // Only tessellated rings from the original V7 retail modelling tools. Pick
    // existing samples, including their seam vertices and normals. Never weld
    // neighbouring products or redraw a label through a simplified silhouette.
    [ScriptedImporter(2,"shelfdetail")]
    public sealed class MarketClosingStockImporter : ScriptedImporter
    {
        internal const string PathName=MarketClosingImporter.Folder+"Grocery.shelfdetail";

        readonly List<Vector3> original=new(),normals=new(),to=new(),toNormals=new();
        readonly List<Vector4> tangents=new(),toTangents=new();
        readonly List<Vector2> uv=new(),toUV=new();
        readonly List<int> indices=new(),triangles=new();
        readonly int[] remap=new int[65536];
        static readonly int[] Cap={0,3,5,6,7}, Potato={0,3,6,10,14,17,20},
            Bell={0,2,5,8,12,16,19,21,22}, Can={0,4,6,8,9,11,13,15},
            Rice={0,2,6,9,12,13}, Liquid={0,2,4,13,24,26,28,30,32},
            Pull={0,5,10,15,20,25,30,35,40};
        public override void OnImportAsset(AssetImportContext ctx)
        {
            var table=ScriptableObject.CreateInstance<MarketClosingStock>();
            table.name="Homeway grocery detail";
            var all=new List<MarketClosingStock.Level>();
            var seen=new HashSet<Mesh>();
            foreach(string row in File.ReadLines(ctx.assetPath)){
                if(string.IsNullOrWhiteSpace(row) || row.StartsWith("#"))continue;
                string[] pair=row.Split(' ');
                string path=AssetDatabase.GUIDToAssetPath(pair[1]);
                if(string.IsNullOrEmpty(path))throw new InvalidDataException("Missing shelf mesh "+pair[1]);
                ctx.DependsOnArtifact(path);
                var source=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!source || !seen.Add(source))throw new InvalidDataException("Invalid shelf entry "+path);
                Mesh model=Reduce(source,pair[0]);
                ctx.AddObjectToAsset(pair[1],model);
                float threshold=pair[0] switch {"cap"=>4.2f,"can"=>6.2f,"liquid"=>6.8f,"bell"=>7.6f,_=>6.5f};
                all.Add(new MarketClosingStock.Level{full=source,distant=model,range=threshold});
            }
            table.levels=all.ToArray();
            all.Clear();
            for(int kind=0;kind<3;kind++)
            for(int fit=0;fit<6;fit++){
                string stem=$"Assets/OutOfService/Generated/MallDetailV3_hanging_merchandise_v2_body_{kind}_{fit}_";
                Mesh ReadCut(bool dense){
                    string path=stem+dense+".asset";
                    ctx.DependsOnArtifact(path);
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh)throw new InvalidDataException(path);
                    return mesh;
                }
                var cut=ReadCut(false);
                var dense=kind==1 && fit==1?null:ReadCut(true); // This pattern has only the standard cut.
                var proxy=RailCut(cut);
                ctx.AddObjectToAsset($"rail{kind}{fit}",proxy);
                foreach(var source in new[]{cut,dense}){
                    if(!source)continue;
                    if((source.bounds.center-proxy.bounds.center).sqrMagnitude>.00001f ||
                        (source.bounds.size-proxy.bounds.size).sqrMagnitude>.00003f)
                        throw new InvalidDataException("Rail outline changed: "+source.name);
                    all.Add(new MarketClosingStock.Level{full=source,distant=proxy,range=8.75f});
                }
            }
            table.apparel=all.ToArray();
            ctx.AddObjectToAsset("grocery",table);
            ctx.SetMainObject(table);
        }
        // Work on the pattern before its last subdivision. Collapse local interior
        // edges only. Do not join disconnected sleeves, hems or UV boundaries.
        static Mesh RailCut(Mesh source)
        {
            var v=source.vertices;
            var n=source.normals;
            var ix=new List<int>(source.triangles);
            var links=new List<int>[v.Length];
            for(int i=0;i<links.Length;i++)links[i]=new List<int>(8);
            var blocked=new bool[v.Length];
            var map=new int[v.Length];
            for(int pass=0;pass<6;pass++){
                Array.Clear(blocked,0,blocked.Length);
                for(int i=0;i<map.Length;i++){links[i].Clear();map[i]=i;}
                for(int i=0;i<ix.Count;i++)links[ix[i]].Add(i);
                int Next(int a,int k)=>ix[a-a%3+(a+k)%3];
                // Around a manifold interior vertex each directed edge has a reverse.
                for(int a=0;a<v.Length;a++){
                    foreach(int i in links[a]){
                        int b=Next(i,1);
                        bool reverse=false;
                        foreach(int j in links[a])if(Next(j,2)==b){reverse=true;break;}
                        if(!reverse){blocked[a]=true;blocked[b]=true;}
                    }
                }
                bool Safe(int a,int b){
                    int shared=0;
                    foreach(int i in links[a]){
                        int l=Next(i,1),r=Next(i,2);
                        foreach(int j in links[b])if(Next(j,1)==l){shared++;break;}
                        if(l==b || r==b)continue;
                        var old=Vector3.Cross(v[l]-v[a],v[r]-v[a]);
                        var edit=Vector3.Cross(v[l]-v[b],v[r]-v[b]);
                        if(Vector3.Dot(old,edit)<.12f*old.sqrMagnitude ||
                            Vector3.Dot(old.normalized,edit.normalized)<.91f)return false;
                    }
                    return shared==2;
                }
                for(int m=0;m<v.Length;m++){
                    int a=pass%2==0?m:v.Length-1-m;
                    if(blocked[a])continue;
                    int pick=-1;float best=.048f*.048f;
                    foreach(int i in links[a]){
                        int b=Next(i,1);
                        if(blocked[b] || Vector3.Dot(n[a],n[b])<.94f)continue;
                        var d=v[b]-v[a];
                        float score=d.sqrMagnitude;
                        if(score>=best || Mathf.Abs(Vector3.Dot(d,n[a]))>.0034f || !Safe(a,b))continue;
                        best=score;pick=b;
                    }
                    if(pick<0)continue;
                    map[a]=pick;
                    foreach(int i in links[a])blocked[Next(i,1)]=true;
                    foreach(int i in links[pick])blocked[Next(i,1)]=true;
                }
                int k=0;
                for(int i=0;i<ix.Count;i+=3){
                    int a=map[ix[i]],b=map[ix[i+1]],c=map[ix[i+2]];
                    if(a==b||b==c||c==a)continue;
                    ix[k++]=a;ix[k++]=b;ix[k++]=c;
                }
                ix.RemoveRange(k,ix.Count-k);
            }
            var result=UnityEngine.Object.Instantiate(source);
            result.name="Rail cut "+source.name;
            result.SetTriangles(ix,0,false);
            result.Optimize();
            result.bounds=source.bounds;
            return result;
        }

        Mesh Reduce(Mesh source,string kind)
        {
            if(!source.isReadable || source.subMeshCount!=1 || source.vertexCount>=remap.Length)
                throw new InvalidDataException("Unexpected retail geometry "+source.name);
            source.GetVertices(original);source.GetNormals(normals);source.GetTangents(tangents);
            source.GetUVs(0,uv);source.GetTriangles(indices,0);
            to.Clear();toNormals.Clear();toUV.Clear();toTangents.Clear();triangles.Clear();
            Array.Clear(remap,0,original.Count);
            int p=0,k=0;
            int Copy(int i){
                if(remap[i]!=0)return remap[i]-1;
                to.Add(original[i]);toNormals.Add(normals[i]);toUV.Add(uv[i]);
                if(tangents.Count!=0)toTangents.Add(tangents[i]);
                remap[i]=to.Count;
                return to.Count-1;
            }
            void Face(int a,int b,int c){
                triangles.Add(Copy(p+a));triangles.Add(Copy(p+b));triangles.Add(Copy(p+c));
            }
            void Strip(int a,int b,int span,int step){
                for(int j=0;j<span;j+=step){
                    int l=a+j,r=b+j;
                    Face(l,r,l+step);Face(l+step,r,r+step);
                }
            }
            void Grid(int stride,int step,int[] rows){
                for(int j=1;j<rows.Length;j++)
                    Strip(rows[j-1]*stride,rows[j]*stride,stride-1,step);
            }
            void Check(bool ok){
                if(!ok)throw new InvalidDataException("Shelf topology changed at "+source.name+" vertex "+p);
            }
            // Match every grid boundary before using its predefined sample pattern.
            while(p<original.Count){
                Check(k+2<indices.Count && indices[k]==p);
                int stride=indices[k+1]-p;
                int count,faces;
                switch(kind){
                    case "cap" when stride==65: Grid(65,8,Cap);count=520;faces=896;break;
                    case "bell" when stride==37: Grid(37,3,Bell);count=851;faces=1584;break;
                    case "root" when stride==33: Grid(33,4,Potato);count=693;faces=1280;break;
                    case "rice" when stride==25: Grid(25,2,Rice);count=350;faces=624;break;
                    case "can" when stride==25: Grid(25,2,Can);count=400;faces=720;break;
                    case "can" when stride==7: Grid(7,2,Pull);count=287;faces=480;break;
                    case "can" when stride==20:
                        // The 20-sided end plates already use the label's silhouette.
                        count=88;faces=80;
                        for(int i=k;i<k+faces*3;i+=3)Face(indices[i]-p,indices[i+1]-p,indices[i+2]-p);
                        break;
                    case "liquid" when stride==33:
                        Grid(33,2,Liquid);
                        Strip(1089,0,32,2);
                        Strip(1122,1089,32,2);
                        for(int j=0;j<32;j+=2){
                            Face(1122+j,1124+j,1155);Face(1156,1058+j,1056+j);
                        }
                        count=1157;faces=2240;break;
                    default:throw new InvalidDataException("Unexpected grid "+source.name+" "+stride);
                }
                int end=k+faces*3;
                Check(end<=indices.Count && p+count<=original.Count);
                for(;k<end;k++)Check((uint)(indices[k]-p)<(uint)count);
                p+=count;
            }
            Check(k==indices.Count && triangles.Count<indices.Count && triangles.Count>0);
            var output=new Mesh{name="Aisle "+source.name};
            output.SetVertices(to);output.SetNormals(toNormals);output.SetUVs(0,toUV);
            if(toTangents.Count!=0)output.SetTangents(toTangents);
            output.SetTriangles(triangles,0,false);output.bounds=source.bounds;
            return output;
        }
    }
}
