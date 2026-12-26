"""Render short, isolated 48 kHz clockwork cues for Fortune Machine."""
from pathlib import Path
import wave
import numpy as np

dest = Path(__file__).resolve().parents[1] / "Assets/Resources/Audio/sfx/mechanic"
rng = np.random.default_rng(777)
rate = 48000
for cue, length in dict(deploy=.5, spin=.875, stop=.4, jackpot=.8, fire=.6, impact=.9).items():
    t = np.arange(round(rate * length)) / rate
    x = np.zeros_like(t)
    def ping(start, f, gain, decay, slide=0):
        u = np.maximum(t-start, 0)
        x[:] += gain * np.minimum(u*620, 1)*np.exp(-u/decay)*np.sin(2*np.pi*(u*f+slide*.038*(1-np.exp(-u/.038))))
    def hiss(start, gain, decay, smooth):
        u = np.maximum(t-start, 0)
        noise = np.convolve(rng.normal(size=len(t)),np.ones(smooth)/np.sqrt(smooth),'same')
        x[:] += gain*noise*np.minimum(1,u*450)*np.exp(-u/decay)
    def click(start, base):
        hiss(start,.11,.012,3)
        for n in (1,1.52,2.68):
            ping(start,base*n,.23/n,.032,120)
    if cue == 'deploy':
        click(0,710); click(.092,960); click(.29,337); ping(.3,108,.53,.071,132)
    elif cue == 'spin':
        for j in range(26):
            click(j/30,520+47*(j%3)+j*14)
        ping(0,161,.13,.65,-112)
    elif cue in ('stop','jackpot'):
        for j in range(3): click(j*.047,409+140*j)
        if cue == 'jackpot':
            for j,f in enumerate([659,831,988,1319]):
                ping(.074+j*.066,f,.39,.17)
                ping(.074+j*.066,2.01*f,.14,.094)
    elif cue == 'fire':
        hiss(0,.28,.092,17); hiss(.06,.084,.22,6); ping(0,62,.82,.12,182); ping(.03,246,.23,.119,950); ping(.015,369,.26,.21,1250); ping(.03,740,.13,.18,1880)
    else:
        hiss(0,.29,.13,32); hiss(.041,.13,.15,4); ping(0,49,.85,.19,130)
        for j in range(10): ping(.04+.032*j,[988,1319,1661,1976][j%4],.13,.13)
    x=np.tanh(x*1.36)*np.minimum(1,(length-t)*35)
    with wave.open(str(dest/f'fortune-{cue}.wav'),'wb') as out:
        out.setparams((1,2,rate,0,'NONE',''))
        out.writeframes((x*27500).astype('<i2').tobytes())
