import { Component, OnInit, AfterViewInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NeighborhoodService, Neighborhood, RankedNeighborhood } from './services/neighborhood.service';
import * as L from 'leaflet';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.css']
})
export class AppComponent implements OnInit, AfterViewInit {
  // Theme state
  isDarkMode = true;

  // Weights (default to 25% each)
  safetyWeight = 25;
  transitWeight = 25;
  educationWeight = 25;
  lifeSkillsWeight = 25;

  // Data
  neighborhoods: RankedNeighborhood[] = [];
  filteredNeighborhoods: RankedNeighborhood[] = [];
  selectedNeighborhood: Neighborhood | null = null;
  activeDetailNeighborhood: Neighborhood | null = null;
  searchTerm = '';
  loading = false;
  loadingDetail = false;

  // Leaflet Map
  private map!: L.Map;
  private geoJsonLayer!: L.GeoJSON;
  private darkTiles!: L.TileLayer;
  private lightTiles!: L.TileLayer;

  constructor(private neighborhoodService: NeighborhoodService) {}

  ngOnInit() {
    this.loadRankings();
  }

  ngAfterViewInit() {
    this.initMap();
  }

  private initMap() {
    const torontoBounds = L.latLngBounds(
      L.latLng(43.38, -79.95), // Southwest corner (expanded)
      L.latLng(44.02, -78.80)  // Northeast corner (expanded)
    );

    this.map = L.map('map', {
      center: [43.71, -79.38],
      zoom: 11,
      minZoom: 11,
      maxZoom: 16,
      maxBounds: torontoBounds,
      maxBoundsViscosity: 1.0,
      zoomControl: false,
      attributionControl: false
    });

    // Dark Tiles
    this.darkTiles = L.tileLayer('https://{s}.basemaps.cartocdn.com/dark_all/{z}/{x}/{y}{r}.png', {
      attribution: '&copy; OpenStreetMap contributors &copy; CARTO',
      bounds: torontoBounds
    });

    // Light Minimal Tiles (CartoDB Positron)
    this.lightTiles = L.tileLayer('https://{s}.basemaps.cartocdn.com/light_all/{z}/{x}/{y}{r}.png', {
      attribution: '&copy; OpenStreetMap contributors &copy; CARTO',
      bounds: torontoBounds
    });

    // Default to dark tiles
    this.darkTiles.addTo(this.map);

    L.control.zoom({
      position: 'bottomright'
    }).addTo(this.map);
  }

  toggleTheme() {
    this.isDarkMode = !this.isDarkMode;
    if (this.isDarkMode) {
      document.body.classList.remove('light-theme');
      this.map.removeLayer(this.lightTiles);
      this.map.addLayer(this.darkTiles);
    } else {
      document.body.classList.add('light-theme');
      this.map.removeLayer(this.darkTiles);
      this.map.addLayer(this.lightTiles);
    }
    // Re-render overlays to use new theme stroke colors
    this.updateMapLayers();
  }

  loadRankings() {
    this.loading = true;
    this.neighborhoodService.getRanking(
      this.safetyWeight / 100,
      this.transitWeight / 100,
      this.educationWeight / 100,
      this.lifeSkillsWeight / 100
    ).subscribe({
      next: (data) => {
        this.neighborhoods = data;
        this.applyFilter();
        this.updateMapLayers();
        this.loading = false;
      },
      error: (err) => {
        console.error('Error fetching rankings', err);
        this.loading = false;
      }
    });
  }

  applyFilter() {
    if (!this.searchTerm.trim()) {
      this.filteredNeighborhoods = this.neighborhoods;
    } else {
      const term = this.searchTerm.toLowerCase();
      this.filteredNeighborhoods = this.neighborhoods.filter(n =>
        n.name.toLowerCase().includes(term)
      );
    }
  }

  selectNeighborhood(id: string) {
    this.loadingDetail = true;
    this.neighborhoodService.getNeighborhood(id).subscribe({
      next: (data) => {
        this.selectedNeighborhood = data;
        this.activeDetailNeighborhood = data;
        this.loadingDetail = false;
        this.focusMapOnNeighborhood(data);
      },
      error: (err) => {
        console.error('Error fetching detail', err);
        this.loadingDetail = false;
      }
    });
  }

  onNeighborhoodSelect(id: string | null) {
    if (id && id !== 'null') {
      this.selectNeighborhood(id);
    } else {
      this.closeDetail();
    }
  }

  closeDetail() {
    this.selectedNeighborhood = null;
    this.resetMapHighlight();
  }

  private resetMapHighlight() {
    if (!this.geoJsonLayer) return;
    this.geoJsonLayer.eachLayer((layer: any) => {
      const score = layer.feature.properties.score;
      layer.setStyle({
        weight: 1,
        color: this.isDarkMode ? 'rgba(255,255,255,0.08)' : 'rgba(28,27,24,0.08)',
        fillOpacity: 0.35,
        fillColor: this.getColorForScore(score)
      });
    });
  }

  private focusMapOnNeighborhood(nh: Neighborhood) {
    try {
      const geom = JSON.parse(nh.geometryJson);
      const tempLayer = L.geoJSON(geom);
      
      const isMobile = window.innerWidth <= 768;
      this.map.fitBounds(tempLayer.getBounds(), {
        paddingTopLeft: isMobile ? [20, 20] : [400, 50],
        paddingBottomRight: isMobile ? [20, 20] : [460, 50],
        maxZoom: 14,
        animate: true,
        duration: 0.8
      });

      this.highlightPolygonOnMap(nh.id);
    } catch (e) {
      console.error('Could not focus map on neighborhood', e);
    }
  }

  private highlightPolygonOnMap(id: string) {
    if (!this.geoJsonLayer) return;

    this.geoJsonLayer.eachLayer((layer: any) => {
      if (layer.feature && layer.feature.properties && layer.feature.properties.id === id) {
        layer.setStyle({
          weight: 3.5,
          color: this.isDarkMode ? '#00f2fe' : '#2951f2',
          fillOpacity: 0.55
        });
        layer.bringToFront();
      } else {
        const score = layer.feature.properties.score;
        layer.setStyle({
          weight: 1,
          color: this.isDarkMode ? 'rgba(255,255,255,0.08)' : 'rgba(28,27,24,0.08)',
          fillOpacity: 0.35,
          fillColor: this.getColorForScore(score)
        });
      }
    });
  }

  private updateMapLayers() {
    if (this.geoJsonLayer) {
      this.map.removeLayer(this.geoJsonLayer);
    }

    const features = this.neighborhoods.map(n => {
      let geom = { type: 'Polygon', coordinates: [] };
      try {
        geom = JSON.parse(n.geometryJson);
      } catch (e) {}

      return {
        type: 'Feature',
        properties: {
          id: n.id,
          name: n.name,
          score: n.customOverallScore
        },
        geometry: geom
      };
    });

    const geoJsonData: any = {
      type: 'FeatureCollection',
      features: features
    };

    this.geoJsonLayer = L.geoJSON(geoJsonData, {
      style: (feature: any) => {
        const score = feature.properties.score;
        return {
          fillColor: this.getColorForScore(score),
          weight: 1,
          opacity: 1,
          color: this.isDarkMode ? 'rgba(255,255,255,0.08)' : 'rgba(28,27,24,0.08)',
          fillOpacity: 0.35
        };
      },
      onEachFeature: (feature: any, layer: any) => {
        layer.on({
          mouseover: (e: any) => {
            const l = e.target;
            const isSelected = this.selectedNeighborhood && this.selectedNeighborhood.id === feature.properties.id;
            if (!isSelected) {
              l.setStyle({
                fillOpacity: 0.5,
                color: this.isDarkMode ? '#e06e5a' : '#d95b43', // Accent color for hover
                weight: 2
              });
            }
          },
          mouseout: (e: any) => {
            const l = e.target;
            if (!this.selectedNeighborhood || this.selectedNeighborhood.id !== feature.properties.id) {
              this.geoJsonLayer.resetStyle(l);
            } else {
              l.setStyle({
                weight: 3.5,
                color: this.isDarkMode ? '#00f2fe' : '#2951f2', // Selected color
                fillOpacity: 0.55
              });
            }
          },
          click: () => {
            this.selectNeighborhood(feature.properties.id);
          }
        });

        // Dynamic tooltips adapting to theme variables
        layer.bindTooltip(`
          <div style="font-weight:600; font-size:12px; color:var(--text-primary); font-family:var(--font-sans);">${feature.properties.name}</div>
          <div style="color:var(--color-primary); margin-top:2px; font-weight:700; font-family:var(--font-sans);">SCORE: ${feature.properties.score}</div>
        `, {
          direction: 'top',
          sticky: true,
          opacity: 0.95
        });
      }
    }).addTo(this.map);

    try {
      if (features.length > 0 && !this.selectedNeighborhood) {
        this.map.fitBounds(this.geoJsonLayer.getBounds(), { padding: [20, 20] });
      }
    } catch (e) {}
  }

  private getColorForScore(score: number): string {
    if (score >= 90) return '#00ff87';
    if (score >= 80) return '#10b981';
    if (score >= 70) return '#34d399';
    if (score >= 60) return '#fbbf24';
    if (score >= 50) return '#f59e0b';
    return '#ef4444';
  }

  getScoreColorClass(score: number): string {
    if (score >= 80) return 'score-high';
    if (score >= 60) return 'score-mid';
    return 'score-low';
  }
}
