import { Vector2D } from '@shared/lib';

export type Breed = 'Yard' | 'British' | 'Sphynx' | 'MaineCoon' | 'Siamese';
export type CoatColor = 'Black' | 'White' | 'Orange' | 'Grey' | 'Siamese' | 'Calico';
export type Character = 'Aggressive' | 'Normal' | 'Friendly';
export type Gender = 'Male' | 'Female';
export type CatAction = 'Stand' | 'Walk' | 'Eat' | 'Pet' | 'Lick' | 'Fight';

export interface CatMovement {
  movementVersion: number;
  action: CatAction;
  startPosition: Vector2D;
  targetPosition: Vector2D;
  speed: number; // units per second
  startedAt: string | number; // timestamp in ISO string or ms
}

export interface CatCoefficients {
  tactility?: number;
  happiness?: number;
  satiety?: number;
}

export interface CatState {
  health: number; // 0..100
  hunger: number; // 0..100
  happiness: number; // 0..100
}

export interface CatDto {
  id: string;
  ownerId: string;
  name: string;
  gender: Gender;
  breed: Breed;
  coatColor: CoatColor;
  character: Character;
  coefficients?: CatCoefficients;
  state: CatState;
  movement: CatMovement;
  isAlive: boolean;
}

export interface CreateCatDto {
  name: string;
  gender: Gender;
  breed: Breed;
  coatColor: CoatColor;
  character: Character;
}
