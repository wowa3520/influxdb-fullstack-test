import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';
import moment from 'moment';

function FuelLevelsChart({ data, aggregationInfo }) {
    // Функция для форматирования UTC времени в локальное время в формате "12:00 21.12.2025"
    const formatTime = (utcTimeString) => {
        return moment.utc(utcTimeString).local().format('HH:mm:ss DD.MM.YYYY');
    };

    // Цвета для разных линий датчиков
    const colors = ['#8884d8', '#82ca9d', '#ffc658', '#ff7300', '#00ff00', '#ff00ff', '#00ffff', '#ff0000'];

    if (!data || Object.keys(data).length === 0) {
        return (
            <div style={{ textAlign: 'center', padding: '20px', color: '#666' }}>
                Нет данных для отображения
            </div>
        );
    }

    // Получаем все уникальные временные метки из всех датчиков
    const allTimes = new Set();
    Object.values(data).forEach(sensorData => {
        sensorData.forEach(item => allTimes.add(item.time));
    });

    // Преобразуем в массив и сортируем
    const sortedTimes = Array.from(allTimes).sort();

    // Создаем объединенные данные для графика
    const formattedData = sortedTimes.map(time => {
        const dataPoint = {
            time: formatTime(time),
            originalTime: time
        };

        // Добавляем значения для каждого датчика
        Object.entries(data).forEach(([sensorId, sensorData]) => {
            const timePoint = sensorData.find(item => item.time === time);
            dataPoint[`sensor_${sensorId}`] = timePoint ? timePoint.value : null;
        });

        return dataPoint;
    });

    console.log('FuelLevelsChart formattedData:', formattedData);

    return (
        <ResponsiveContainer width="100%" height={600}>
            <LineChart
                data={formattedData}
                margin={{ top: 5, right: 10, left: 10, bottom: 5 }}
            >
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis 
                    dataKey="time" 
                    label={{ value: 'Время', position: 'insideBottom', offset: 10 }}
                    angle={-45}
                    textAnchor="end"
                    height={150}
                />
                <YAxis 
                    label={{ value: 'Уровень топлива (л)', angle: -90, position: 'insideLeft' }}
                />
                <Tooltip />
                <Legend />
                {Object.keys(data).map((sensorId, index) => (
                    <Line 
                        key={sensorId}
                        type="monotone" 
                        dataKey={`sensor_${sensorId}`}
                        stroke={colors[index % colors.length]}
                        activeDot={{ r: 6 }}
                        name={`Датчик ${sensorId}`}
                        connectNulls={false}
                        dot={false}
                    />
                ))}
            </LineChart>
        </ResponsiveContainer>
    );
}

export default FuelLevelsChart;