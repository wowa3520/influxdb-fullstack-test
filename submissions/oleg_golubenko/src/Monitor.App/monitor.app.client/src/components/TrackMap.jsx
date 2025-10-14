import { MapContainer, TileLayer, Polyline, CircleMarker, Tooltip, useMap } from 'react-leaflet';
import { useEffect } from 'react';
import moment from 'moment';
import 'leaflet/dist/leaflet.css';

// Fix for Leaflet marker icons in bundlers
import L from 'leaflet';
import markerIcon2x from 'leaflet/dist/images/marker-icon-2x.png';
import markerIcon from 'leaflet/dist/images/marker-icon.png';
import markerShadow from 'leaflet/dist/images/marker-shadow.png';

// Configure default marker icon
L.Marker.prototype.options.icon = L.icon({
    iconUrl: markerIcon,
    iconRetinaUrl: markerIcon2x,
    shadowUrl: markerShadow,
    iconSize: [25, 41],
    iconAnchor: [12, 41],
    popupAnchor: [1, -34],
    tooltipAnchor: [16, -28],
    shadowSize: [41, 41]
});

function TrackMap({ data }) {
    // Функция для форматирования UTC времени в локальное время в формате "12:00 21.12.2025"
    const formatTime = (utcTimeString) => {
        return moment.utc(utcTimeString).local().format('HH:mm:ss DD.MM.YYYY');
    };

    if (!data || data.length === 0) {
        return (
            <div style={{ textAlign: 'center', padding: '20px', color: '#666' }}>
                Нет данных для отображения
            </div>
        );
    }

    // Подготовка данных для карты
    const trackPoints = data.map(point => [point.lat, point.lon]);
    
    // Вычисляем границы маршрута
    const latitudes = data.map(point => point.lat);
    const longitudes = data.map(point => point.lon);
    
    const bounds = [
        [Math.min(...latitudes), Math.min(...longitudes)], // юго-западный угол
        [Math.max(...latitudes), Math.max(...longitudes)]  // северо-восточный угол
    ];

    // Вычисляем центр карты
    const center = [
        (Math.min(...latitudes) + Math.max(...latitudes)) / 2,
        (Math.min(...longitudes) + Math.max(...longitudes)) / 2
    ];

    // Определяем начальную и конечную точки
    const startPoint = data[0];
    const endPoint = data[data.length - 1];

    // Компонент для автоматического масштабирования карты под маршрут
    const FitBoundsController = ({ bounds }) => {
        const map = useMap();
        
        useEffect(() => {
            if (bounds && bounds.length === 2) {
                // Устанавливаем границы с отступами для лучшего отображения
                map.fitBounds(bounds, { 
                    padding: [20, 20],
                    maxZoom: 16 // ограничиваем максимальное приближение
                });
            }
        }, [map, bounds]);

        return null;
    };

    return (
        <div style={{ height: '500px', width: '100%' }}>
            <MapContainer 
                center={center} 
                zoom={13}
                style={{ height: '100%', width: '100%' }}
            >
                <FitBoundsController bounds={bounds} />
                <TileLayer
                    url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
                    attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                />
                
                {/* Маршрут */}
                <Polyline 
                    positions={trackPoints} 
                    color="blue" 
                    weight={3}
                    opacity={0.7}
                />
                
                {/* Начальная точка (зеленая) */}
                <CircleMarker 
                    center={[startPoint.lat, startPoint.lon]} 
                    radius={8}
                    color="green"
                    fillColor="lightgreen"
                    fillOpacity={0.8}
                >
                    <Tooltip permanent={false}>
                        <div>
                            <strong>Начальная точка</strong><br />
                            Время: {formatTime(startPoint.time)}<br />
                            Координаты: {startPoint.lat.toFixed(6)}, {startPoint.lon.toFixed(6)}
                        </div>
                    </Tooltip>
                </CircleMarker>
                
                {/* Конечная точка (красная) */}
                <CircleMarker 
                    center={[endPoint.lat, endPoint.lon]} 
                    radius={8}
                    color="red"
                    fillColor="lightcoral"
                    fillOpacity={0.8}
                >
                    <Tooltip permanent={false}>
                        <div>
                            <strong>Конечная точка</strong><br />
                            Время: {formatTime(endPoint.time)}<br />
                            Координаты: {endPoint.lat.toFixed(6)}, {endPoint.lon.toFixed(6)}
                        </div>
                    </Tooltip>
                </CircleMarker>
                
                {/* Промежуточные точки (только для детального просмотра, если точек немного) */}
                {data.length <= 50 && data.slice(1, -1).map((point, index) => (
                    <CircleMarker 
                        key={index}
                        center={[point.lat, point.lon]} 
                        radius={3}
                        color="blue"
                        fillColor="lightblue"
                        fillOpacity={0.6}
                    >
                        <Tooltip>
                            <div>
                                Время: {formatTime(point.time)}<br />
                                Координаты: {point.lat.toFixed(6)}, {point.lon.toFixed(6)}
                            </div>
                        </Tooltip>
                    </CircleMarker>
                ))}
            </MapContainer>
        </div>
    );
}

export default TrackMap;