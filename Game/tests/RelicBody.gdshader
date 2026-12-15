shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled;
uniform sampler2D sheet : source_color, filter_nearest;

void vertex() {
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
}

void fragment() {
    vec4 c=texture(sheet,UV);
    vec2 size=vec2(textureSize(sheet,0));
    vec2 cell=floor(UV*size/vec2(144.,64.));
    vec2 p=floor(mod(UV*size,vec2(144.,64.)));
    float f=cell.x+18.*cell.y;
    vec2 dy=vec2(0.,1./size.y);
    float rim=min(texture(sheet,UV-dy).a,texture(sheet,UV+dy).a);
    if(p.y<2. || p.x>142.) rim=0.;
    vec3 metal=max(vec3(.04),c.rgb-vec3(.073))*vec3(2.,2.2,2.65);
    ALBEDO=metal+vec3(.33,.38,.46)*(1.-rim);
    ALPHA=c.a;
    if(c.r>.55) {
        // Restore the cloak under the original flame.
        if((f<=46. || f>=160.) && p.x<76. && p.y>=46.) {
            ALBEDO=vec3(.045,.037,.075);
        } else if(f==47. && p.x<77. && p.y>39.) {
            ALBEDO=vec3(.08,.065,.11);
        } else {
            ALPHA=0.;
        }
    }
}
