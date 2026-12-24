"""Instrumental sketches. Run with numpy, scipy, soundfile, mido. Outputs stay outside Resources."""
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
import soundfile as sf
import mido

out = Path('bin/Siege')
out.mkdir(exist_ok=True, parents=True)
sr = 44100
pi = np.pi
sin = np.sin
exp = np.exp
rng = np.random.default_rng(2317)
titles = ['Welcome to the Darkest Hour', 'Sector Valden', 'Imperial Spear',
          'Pride of the Colonies', 'Republican Dream']
tempos = [180,196,205,105,78]
bars = [48,52,56,28,20]

def filt(x, freq, kind='lowpass', order=2):
    return sosfilt(butter(order, freq, btype=kind, fs=sr, output='sos'), x)

def put(x, start, level, pan=0, wet=.08):
    k = max(0, round(start*sr))
    n = min(len(x), len(mix)-k)
    if n <= 0:
        return
    x = x[:n]*level
    mix[k:k+n,0] += x*np.sqrt(1-pan)
    mix[k:k+n,1] += x*np.sqrt(1+pan)
    send[k:k+n] += x*wet

def event(ch, at, length, pitch, amp):
    tick = max(0,round(at*480))
    events.append((tick, ch, pitch, min(125, int(amp*90)+20)))
    events.append((tick+max(1,round(length*480)),ch,pitch,0))

def note(ch, at, length, pitch, amp=1, pan=0, bend=0, harmonic=False):
    event(ch,at,length,pitch,amp)
    dur = length*beat
    release = [.9,.45,.055,.04,.16,.28,.2][ch]
    t = np.arange(int(sr*(dur+release)))/sr
    f = 440*2**((pitch-69)/12)
    atk = [.004,.19,.008,.001,.004,.003,.012][ch]
    env = (1-exp(-t/atk))*exp(-np.maximum(t-dur,0)*6/release)
    a = 2*pi*t*f
    if ch == 0:
        x = sum(v*sin(a*k*(1+.00014*k*k))*exp(-t*k*.88)
                for k,v in enumerate([0,1,.48,.29,.12,.08,.04,.06]))
        x += .05*rng.normal(size=len(t))*exp(-t*120)
        put(x*env, at*beat, .145*amp,pan,.32)
    elif ch == 1:
        x = sum((sin(a*k+sin(t*3)*.65)+sin(a*k*1.004))/(2*k**1.25) for k in range(1,10))
        put(x*env,at*beat,.092*amp,pan,.46)
    elif ch == 2:
        x = np.tanh(1.7*sin(a)+.52*sin(2*a)+.24*sin(3*a))
        put(x*env,at*beat,.28*amp,0,0)
    elif ch == 3:
        # Two independent palm-muted takes. Slightly sharp pick attack, fifth and octave into saturation.
        for side in (-1,1):
            b = a*(1+side*.002+rng.normal()*.0007)+.42*(1-exp(-t*80))
            def string(p):
                return sin(p)+.42*sin(p*2)+.18*sin(p*4)+.09*sin(p*7)
            x = string(b)+.79*string(b*1.498)+.52*string(b*2.003)
            x += .42*rng.normal(size=len(t))*exp(-t*130)
            muted = length < .55
            x = np.tanh(x*exp(-t*(16 if muted else 1.7))*3.8)
            x = filt(filt(x,92,'highpass'),3200 if muted else 4300,order=4)
            put(x*env,at*beat+rng.uniform(0,.009),.187*amp,side*.84,.055)
    elif ch == 4:
        cents = .16*sin(2*pi*t*5.7)*np.minimum(1,t*5)+bend*np.clip((t-.03)/.145,0,1)
        p = np.cumsum(2*pi*f/sr*2**(cents/12))
        x = sin(p)+.46*sin(p*2)+.32*sin(p*3)
        if harmonic:
            x = x*exp(-t*32)+.86*sin(4*p)
        x = filt(np.tanh(x*2.55),4900,order=4)
        for delay,g,pos in [(0,1,pan),(.75,.24,-.65),(1.5,.13,.65)]:
            put(x*env, (at+delay)*beat,.18*amp*g,pos,.23)
    elif ch == 5:
        x = sin(a+sin(a*2.003)*2.1*exp(-t*8))*exp(-t*2.35)
        put(x*env,at*beat,.18*amp,pan,.36)
    else:
        x = sin(a+.07*sin(31*t))+.33*sin(a*2)+.18*sin(a*3)
        put(x*env,at*beat,.138*amp,pan,.24)

def drum(at, key, amp=1):
    event(9, at,.12,key,amp)
    t = np.arange(int(sr*(1.55 if key==49 else .44)))/sr
    noise = rng.normal(size=len(t))
    pan = 0
    if key==36:
        x = sin(2*pi*(52*t+2.9*(1-exp(-t*53))))*exp(-t*14)+.23*noise*exp(-t*330)
    elif key==38:
        x = (.53*sin(2*pi*184*t+1.6*sin(t*90))+.38*filt(noise,1300,'highpass'))*exp(-t*14)
    else:
        pan = -.46 if key==49 else .38
        x = filt(noise,6800,'highpass')*(.145 if key==49 else .105)*exp(-t*(3.3 if key==49 else 40))
    put(x,at*beat,.75*amp,pan,.02 if key==36 else .19)

# Each pair gives a bass note and the third above it.
progressions = [
    [(38,3),(34,4),(31,3),(33,4),(38,3),(41,4),(34,4),(33,4)],
    [(40,3),(41,4),(36,4),(35,3),(40,3),(43,4),(41,4),(35,4)],
    [(38,3),(38,3),(34,4),(36,4),(38,3),(41,4),(43,3),(33,4)],
    [(37,3),(33,4),(40,4),(35,4),(37,3),(32,3),(33,4),(30,3)],
    [(45,4),(40,4),(42,3),(38,4),(45,4),(37,3),(38,4),(40,4)]]
themes = [
    [74,69,77,76,74,72,70,69,67,74,70,69,64,69,73,76],
    [76,71,79,77,76,77,83,81,79,72,76,71,74,78,77,71],
    [74,69,81,77,76,77,81,86,82,77,74,70,72,76,79,84],
    [73,68,76,75,73,71,69,64,68,71,76,80,78,75,71,68],
    [81,76,85,83,80,76,71,76,78,81,85,88,86,81,78,76]]

def score(i):
    for bar in range(bars[i]):
        at = bar*4
        root,third = progressions[i][bar%8]
        motif = themes[i][(bar%4)*4:(bar%4+1)*4]
        if i==4 and bar>=10:
            root,third = [(45,3),(41,4),(36,4),(43,4)][(bar-10)%4]
            motif = [n-1 if n%12 in (1,6,8) else n for n in motif]
        if bar==bars[i]-1:
            root,third = progressions[i][0][0],3
            motif = [root+36]*4
        chord = [root+12,root+19,root+24,root+24+third]
        for j,n in enumerate(chord):
            note(1,at,4,n,.76 if i<3 else 1,(-1)**j*.6)
        if bar==bars[i]-1:
            note(0,at,3,root+24)
            note(2,at,3,root)
            if i<3:
                note(3,at,3,root)
                drum(at,49)
            break
        if i>=3:
            for j,n in enumerate(motif):
                if j==1 and bar%2: continue
                note(5 if i==4 or bar%8>=4 else 0,at+[0,.75,1.5,3][j],[.7,.67,1.4,.85][j],n-12,.94,.13)
            for j in range(8):
                if bar%8>=2:
                    note(5,at+j*.5,.34,chord[[0,1,3,2,1,2,3,1][j]]+12,.39,.62*sin(j))
            if bar>=3:
                for j in [0,1.75,2.5]:
                    note(2,at+j,.64 if j else 1.4,root-12 if root>35 else root,.8)
            if 4<=bar<bars[i]-3 and bar not in (10,11,16):
                for j in ([0,1.5,2,3.75] if i==3 else [0,2.5]): drum(at+j,36,.75)
                for j in [1,3]: drum(at+j,38,.51)
                for j in range(8): drum(at+j*.5,42,.49 if j%2 else .27)
            if bar>=8:
                note(6,at,2.7,chord[3],.65,-.25)
            continue
        if bar < [8,4,4][i] or (i==1 and 24<=bar<30):
            for j,n in enumerate(motif): note(0,at+j,1.15,n-12,1)
            if i==2 or bar>=6:
                for j in range(8): drum(at+j/2,38,.3+.07*j)
            continue
        if bar%4==0: drum(at,49)
        for j in range(8):
            drum(at+j/2,42,.93 if j%2 else .65)
            if j in (2,6) or (i==1 and bar%8>4 and j%2): drum(at+j/2,38,.94)
        ticks = [[0,2,3,6,8,10,11,14],[0,2,4,6,8,10,12,14],[0,2,3,4,6,7,8,10,11,12,14,15]][i]
        if bar%8==7: ticks = list(range(16))
        for j in ticks: drum(at+j/4,36,.85 if j%4 else 1)
        for j in range(4): note(2,at+j,.93,root,.89)
        for j in ticks:
            n = root if j%8<6 else root+[7,1,12][i]
            note(3,at+j/4,.66 if j%8==0 and i==0 else .21,n,.87 if j%4 else 1)
        if i==0 and 24<=bar<32 or i==2 and 36<=bar<44:
            arp = [0,third,7,12,7,third,7,12,12+third,12,7,third,0,7,third,7]
            for j,v in enumerate(arp): note(4,at+j/4,.27,root+24+v,.82)
        elif i==1 and bar%8>=4:
            for j in range(16): note(4,at+j/4,.245,motif[j//4],.66,-.16)
        else:
            for j,n in enumerate(motif):
                bend = 2 if j==2 and bar%2==0 else 0
                note(4,at+[0,.75,1.5,3][j],[.72,.69,1.42,.97][j],n-bend,.96,.08,bend,j==3 and bar%8==3)
                if bar>=bars[i]-12: note(6,at+j,.95,n-12,.8,-.4)

def export_midi(path):
    midi = mido.MidiFile()
    track = mido.MidiTrack()
    midi.tracks.append(track)
    track.append(mido.MetaMessage('set_tempo',tempo=mido.bpm2tempo(tempos[i])))
    for ch,program in enumerate([0,48,33,30,29,4,60]):
        track.append(mido.Message('program_change',channel=ch,program=program))
    prev = 0
    for tick,ch,p,v in sorted(events):
        track.append(mido.Message('note_on',channel=ch,note=p,velocity=v,time=tick-prev))
        prev = tick
    midi.save(path)

for i,title in enumerate(titles):
    beat = 60/tempos[i]
    events = []
    mix = np.zeros((int((bars[i]*4*beat+2)*sr),2),dtype='float32')
    send = np.zeros(len(mix),dtype='float32')
    score(i)
    for channel in range(2):
        t = np.arange(2*sr)/sr
        ir = filt(rng.normal(size=len(t)),5400)*exp(-t*3.2)*(t>.028)
        mix[:,channel] += fftconvolve(send,ir/np.linalg.norm(ir))[:len(send)]
        mix[:,channel] = filt(mix[:,channel],30,'highpass')
    mix[-sr*2:] *= np.linspace(1,0,sr*2)[:,None]
    mix = .93*np.tanh(mix*.217/mix.std())
    path = out/f'{i+1:02} {title}'
    sf.write(str(path)+'.wav',mix,sr)
    export_midi(str(path)+'.mid')
    print(title,len(mix)/sr,mix.std(),flush=True)

