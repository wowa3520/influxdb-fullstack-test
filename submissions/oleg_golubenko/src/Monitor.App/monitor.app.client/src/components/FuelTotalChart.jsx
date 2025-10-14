import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';
import moment from 'moment';

function FuelTotalChart({ data, aggregationInfo }) {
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

    // Преобразуем данные, форматируя время
    const formattedData = data.map(item => ({
        ...item,
        time: formatTime(item.time),
        originalTime: item.time
    }));

    console.log('FuelTotalChart formattedData:', formattedData);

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
                    label={{
                        value: 'Уровень топлива (л)', angle: -90, position: 'insideLeft'
                    }}
                />
                <Tooltip />
                <Legend />
                <Line
                    type="monotone"
                    dataKey="value"
                    stroke="#22aa00"
                    activeDot={{ r: 8 }}
                    name="Общий уровень топлива"
                />
            </LineChart>
        </ResponsiveContainer>
    );
}

export default FuelTotalChart;