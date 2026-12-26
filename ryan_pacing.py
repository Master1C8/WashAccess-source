"""Match every recorded input to the classroom timeline, including reading pauses."""
from math import ceil
from ryan_dialogue import dialogue, read_aloud

def shifted(lesson,holds,fps):
    def offset(t):
        return t+sum(n for f,n in holds if f<=round(t*fps))/fps
    result=type(lesson)([(offset(t),k,x) for t,k,x in lesson.ev],
                        lesson.rawframes+sum(n for _,n in holds))
    result.holds=holds
    result.frames=result.rawframes+17*fps
    result.duration=result.frames/fps
    return result

def arrange(raw,work,script,speak,fps,rate):
    turns=list(dialogue(raw))
    # Teaching notes that belong in a menu are delivered while that menu is
    # visible. Do not play a second voice over a character or a response.
    queue=[]
    notes={}
    for t,role,text,key in script(raw):
        if any(a<=t<=b for a,b,_,_ in turns):
            notes[text]=role
            continue
        if text.startswith('After the conversation') or text.startswith('Ryan has a question'):continue
        if text.startswith('F one for controls'):t=raw.rawframes/fps+6.5
        queue.append((t,role,text,key))
    for t,press,role,content in turns:queue.append((t,role,content,press))
    queue.sort()
    holds=[]
    cues=[]
    panels=[]
    def time(t):
        return t+sum(n for f,n in holds if f<=round(t*fps))/fps
    def extend(at,until):
        add=ceil((until-time(at))*fps-1e-6)
        if add<=0:return
        frame=round(at*fps)
        assert 0<frame<raw.rawframes and (not holds or frame>=holds[-1][0]),(at,until)
        holds.append((frame,add))
    def say(start,role,text,button=None):
        voice=speak(work,role,read_aloud(text))
        stop=start+len(voice)/rate
        assert not cues or start>=cues[-1][1]+.32,(cues[-1][:4],start,text)
        cues.append((start,stop,role,text,voice,button))
        return stop
    def instruction(prefix):
        return next(x for x in notes if x.startswith(prefix))
    first_rinse=next(t for t,x in raw.work if x=="Rinse off the foam")
    menu=0
    for index,(at,role,text,button) in enumerate(queue):
        nxt=queue[index+1][0] if index+1<len(queue) else raw.duration+5
        start=time(at)
        if role=='Ryan':
            # The standalone ellipsis is a deliberate beat, not a failed utterance.
            pause=text=='...'
            end=say(start+.28,'Guide' if pause else role,'Ryan pauses.' if pause else text,button)
            limit=max(start+5.5,start+len(text)/11+1.5,end+2.3)
            if pause:
                end=say(end+1.4,'Guide','After the conversation, press F three.')
                limit=max(limit,end+2.5)
            if at==next(a for a,_,r,_ in turns if r=='Ryan' and a>first_rinse):
                end=say(end+1.25,'Guide','Press period.')
                limit=max(limit,end+2.5)
            extend(button,limit)
            panels.append(dict(start=start,stop=time(nxt),speaker='Ryan',line=text))
        elif role=='Replies':
            menu+=1
            clock=start+.4
            if menu==1:
                clock=say(clock,'Guide',instruction('Review replies'))+1.7
            if menu==2:
                clock=say(clock,'Narrator',instruction('The helper stops'))+1.65
            if menu==4:
                clock=say(clock,'Narrator',instruction('If you miss a line'))+1.65
            if menu==5:
                clock=say(clock,'Narrator',instruction('Ryan is ready to leave'))+1.65
            reads=[]
            for i,option in enumerate(text,1):
                reads.append(clock)
                prompt=f'Reply {i} of {len(text)}.'
                end=say(clock,'Guide',prompt)
                end=say(end+.65,'Kobold',option,button if i==len(text) else None)
                clock=max(end+1.65,clock+5.5)
            extend(button,clock+2)
            press=time(button)
            end=say(press+.2,'Guide','Reply one selected.')
            extend(nxt,max(press+4.5,end+2.1))
            panels.append(dict(start=start,stop=time(nxt),speaker='Replies',line=panels[-1]['line'],
                               options=text,reads=reads,press=press,selected=1))
        else:
            end=say(start,role,text,button)
            if button and button<=nxt:
                assert at<button<=nxt,(at,text,button,nxt)
                extend(button,end+2.5)
            if nxt<raw.rawframes/fps:
                gap=1.15
                if queue[index+1][1]=='Ryan':gap=2
                extend(nxt,end+gap)
                # Both lanes remain visible during the other's speech. Only
                # reserve extra reading time when the same lane will change.
                if queue[index+1][1] in (role,'Ryan'):
                    extend(nxt,start+max(6,len(text)/12+1.5))
    movie=shifted(raw,holds,fps)
    movie.panels=panels
    return movie,[(a,b,role,line,v,time(k) if k else None) for a,b,role,line,v,k in cues]
