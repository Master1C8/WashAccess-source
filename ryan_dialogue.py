"""Read the recorded branch and its offered responses from the owner's two game tables."""
from pathlib import Path
import re
import struct

# Yarn IDs from Ryan_1_intro, Ryan_1_required and Ryan_1_Outro in menu order.
OPTIONS = [
    ('c3d3da41',),
    ('da17b746','f676b9a8'),
    ('82e2c158','14d2c62f'),
    ('5fd7bc69','c70bea2d'),
    ('6289a322','11306335','3d516ddb'),
    ('249500dc',)
]
LINES = ('a8779ebf 55e3dd36 efb2d4af 7982d3d8 4c27b031 f15b014f 676b0638 9b26ac5f '
         '0d16ab28 c9e7bb1e eb6ae4c3 7d5ae3b4 f2ae89c4 649e8eb3 decf872a '
         '4d3233a1 4d3233a1 4d3233a1 78975048 65a41bc5 f4b9a455 87006442 '
         '08f40e32 b2a507ab b588bf4c').split()
WANTED=set(LINES).union(*OPTIONS)

def table(asset):
    # The two copies of build 317a98f0 use identical IDs and distinct string arrays.
    data=asset.read_bytes()
    first=data.index(b'line:3fdb9d01')
    def number(i):return struct.unpack_from('<I',data,i)[0]
    count=number(first-8)
    ptr=first+count*20
    assert count==1839 and number(ptr-4)==count
    found={}
    for i in range(count):
        key=data[first+i*20+5:first+i*20+13].decode('ascii')
        size=number(ptr)
        assert ptr+4+size<=len(data)
        if key in WANTED:
            assert key not in found
            text=data[ptr+4:ptr+4+size].decode()
            found[key]=re.sub(r'</?i>','',text)
        ptr+=28+(size+3)//4*4
    assert found.keys()==WANTED
    return found

def dialogue(lesson):
    base=Path.home()/'Documents/DragNWash.app/Contents/Resources'
    local=table(base/'Data/sharedassets2.assets')
    english=table(base/'VNRevival/dragons-vnrevival/original-backup/sharedassets2.assets')
    # The "choice" detector can miss a menu and can fire again after Enter.
    # Use focus speech for the selected row, then pair with the actual key.
    turns=[]
    row=choice=0
    for at,kind,value in lesson.ev:
        if kind=='line':
            key=LINES[row]
            assert local[key]==value,(at,key,value)
            turns.append((at,'Ryan',english[key],'Period'))
            row+=1
        elif kind=='speech' and value.startswith('Ответ '):
            match=re.fullmatch(r'Ответ (\d+) из (\d+)\. (.+)',value)
            ids=OPTIONS[choice]
            assert match and int(match[1])==1 and int(match[2])==len(ids) and local[ids[0]]==match[3]
            turns.append((at,'Replies',[english[k] for k in ids],'Enter'))
            choice+=1
    assert row==len(LINES) and choice==len(OPTIONS)
    inputs=[(at,name) for at,name in lesson.keys.events if name in ('Period','Enter','Tab')]
    assert len(inputs)==len(turns)
    for i,((at,role,content,button),(press,key)) in enumerate(zip(turns,inputs)):
        assert key==button and at<press and (i==0 or inputs[i-1][0]<at)
        yield at,press,role,content

def read_aloud(text):
    # Keep the original captions. Expand spellings the local voices misread.
    return text.replace("My names Ryan","My name's Ryan").replace("Its a nice","It's a nice").replace(
        "Drag'n wash","Dragon Wash").replace('Mhm!', 'Uh-huh!').replace('Brrr!', 'Brr!')
