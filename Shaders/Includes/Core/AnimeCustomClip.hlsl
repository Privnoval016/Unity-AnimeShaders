#ifndef ANIME_CUSTOM_CLIP_INCLUDED
#define ANIME_CUSTOM_CLIP_INCLUDED

// A clip of an entry shader's own, called by every pass so a clipped pixel is gone from the colour, the line, the rim,
// the shadow, the depth, the normals, the hair's depth and the
// eyes' mark alike. An entry shader defines ANIME_CUSTOM_CLIP in its HLSLINCLUDE and, before
// each pass's include, void AnimeCustomClip(float2 uv1), given the mesh's second UV set; without the define nothing here
// adds a vertex input, an interpolator or a discard. A pass places the three pieces: its vertex input, its interpolator
// (on a slot it leaves free) and the copy between them; its fragment calls ANIME_CLIP.

#if defined(ANIME_CUSTOM_CLIP)
    #define ANIME_CLIP_INPUT float2 clipTexcoord : TEXCOORD1;
    #define ANIME_CLIP_INTERPOLATOR(slot) float2 clipUV : slot;
    #define ANIME_CLIP_COPY(input, output) output.clipUV = input.clipTexcoord;
    #define ANIME_CLIP(input) AnimeCustomClip(input.clipUV);
#else
    #define ANIME_CLIP_INPUT
    #define ANIME_CLIP_INTERPOLATOR(slot)
    #define ANIME_CLIP_COPY(input, output)
    #define ANIME_CLIP(input)
#endif

#endif
