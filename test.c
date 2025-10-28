#include <stdio.h>
typedef struct{
int horsepower;
float torque;
} Engine;

typedef struct {
    float x, y, z;
} vec3;
typedef struct{
vec3 pos;
vec3 vel;
float mass;
} RigidBody;

Engine myEngine = {
.horsepower = 450,
.torque = 550.5f
};

void main(){
RigidBody rb =    {.pos = {0.0f, 0.0f, 0.0f},.vel = {0.0f, 0.0f, 1.0f},.mass = 1500.5f};

int torque = 500;

printf("torque: %d\n", torque);
printf("HP: %d\n", myEngine.horsepower);
printf("engine torque: %.2f\n", myEngine.torque);
printf("rb mass: %.2f\n", rb.mass);
}

