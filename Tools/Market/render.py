import bpy as b, gzip,struct,io,mathutils,math
import tempfile, os
out = os.path.abspath("Tools/Market")
tmp = tempfile.TemporaryDirectory()
texture = os.path.join(tmp.name,"atlas.png")
s=io.BytesIO(gzip.decompress(open("Files/Assets/Scripts/Market/Resources/CivicStalls.bytes","rb").read()))
def read(t):return struct.unpack('<'+t,s.read(struct.calcsize('<'+t)))
open(texture,'wb').write(s.read(read('i')[0]))
b.ops.wm.read_factory_settings(use_empty=True)
mat=b.data.materials.new('kit');mat.use_nodes=True; n=mat.node_tree.nodes; t=n.new('ShaderNodeTexImage');t.image=b.data.images.load(texture);mat.node_tree.links.new(t.outputs[0],n['Principled BSDF'].inputs[0])
stalls=[]
for k in range(18):
 vs=[];fs=[];uv=[]
 for j in range(read('i')[0]):
  f=[]
  for l in range(read('B')[0]):
   x,y,z,u,v=read('hhhHH');f.append(len(vs));vs.append((x/10000,-z/10000,y/10000));uv.append((u/65535,v/65535))
  fs.append(f)
 m=b.data.meshes.new('stall');m.from_pydata(vs,[],fs);m.update()
 lyr=m.uv_layers.new()
 for a in m.loops:lyr.data[a.index].uv=uv[a.vertex_index]
 o=b.data.objects.new('stall',m);b.context.collection.objects.link(o);o.data.materials.append(mat);o.location.x=k*4.7;stalls.append(o)
b.ops.mesh.primitive_plane_add(size=200)
b.ops.object.light_add(type='SUN',rotation=(.52,-.21,-.41));b.context.object.data.energy=2.4
b.ops.object.camera_add();c=b.context.object;sc=b.context.scene;sc.camera=c;sc.render.engine='CYCLES';sc.cycles.samples=32;sc.cycles.use_denoising=False;sc.world=b.data.worlds.new("light");sc.world.color=(.68,.74,.84)
sc.render.resolution_x=1600;sc.render.resolution_y=650;sc.render.resolution_percentage=100
for i,o in enumerate(stalls[12:]):
 o.location.x=(i%3)*3.15
sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=89
for k in range(4):
 for i,obj in enumerate(stalls):obj.hide_render=(i//2!=k if k<2 else i<12 or (i-12)//3!=k-2)
 x=k*9.4+2.35 if k<2 else 3.15;c.location=(x+.48,-9.4,2.1);c.rotation_euler=(mathutils.Vector((x,0,1.56))-c.location).to_track_quat('-Z','Y').to_euler();c.data.lens=30
 sc.render.filepath=os.path.join(out,f'pair{k}.jpg' if k<2 else f'park{k}.jpg');b.ops.render.render(write_still=True)
