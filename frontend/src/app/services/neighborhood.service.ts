import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface CrimeStatistic {
  id: number;
  crimeType: string;
  year: number;
  count: number;
  ratePer100k: number;
}

export interface Amenity {
  id: number;
  name: string;
  type: string;
  latitude: double;
  longitude: double;
}

export interface Neighborhood {
  id: string;
  name: string;
  number: number;
  geometryJson: string;
  population: number;
  averageIncome: number;
  averageRent: number;
  safetyScore: number;
  transitScore: number;
  educationScore: number;
  lifeSkillsScore: number;
  overallScore: number;
  aiSummary?: string;
  crimeStatistics?: CrimeStatistic[];
  amenities?: Amenity[];
}

export interface RankedNeighborhood {
  id: string;
  name: string;
  number: number;
  geometryJson: string;
  population: number;
  averageIncome: number;
  averageRent: number;
  scores: {
    safetyScore: number;
    transitScore: number;
    educationScore: number;
    lifeSkillsScore: number;
    originalOverall: number;
  };
  customOverallScore: number;
}

// Angular types don't have "double", use "number"
type double = number;

@Injectable({
  providedIn: 'root'
})
export class NeighborhoodService {
  private apiUrl = 'http://localhost:5092/api/neighborhoods';

  constructor(private http: HttpClient) { }

  getNeighborhoods(): Observable<Neighborhood[]> {
    return this.http.get<Neighborhood[]>(this.apiUrl);
  }

  getNeighborhood(id: string): Observable<Neighborhood> {
    return this.http.get<Neighborhood>(`${this.apiUrl}/${id}`);
  }

  getRanking(
    safety: number,
    transit: number,
    education: number,
    lifeSkills: number
  ): Observable<RankedNeighborhood[]> {
    return this.http.get<RankedNeighborhood[]>(
      `${this.apiUrl}/ranking?safetyWeight=${safety}&transitWeight=${transit}&educationWeight=${education}&lifeSkillsWeight=${lifeSkills}`
    );
  }
}
