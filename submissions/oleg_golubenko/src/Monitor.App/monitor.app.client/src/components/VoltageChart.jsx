import { LineChart, Line, XAxis, YAxis, CartesianGrid, Tooltip, Legend, ResponsiveContainer } from 'recharts';
import moment from 'moment';

function VoltageChart({ data }) {
    // Function to format UTC time to local time in the format "HH:mm:ss DD.MM.YYYY"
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

    // Transform data by formatting the time
    const formattedData = data.map(item => ({
        ...item,
        time: formatTime(item.time),
        originalTime: item.time
    }));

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
                    label={{ value: 'Напряжение (В)', angle: -90, position: 'insideLeft' }}
                />
                <Tooltip />
                <Legend />
                <Line 
                    type="monotone" 
                    dataKey="value" 
                    stroke="#82ca9d" 
                    activeDot={{ r: 8 }}
                    name="Основное напряжение питания"
                />
            </LineChart>
        </ResponsiveContainer>
    );
}

export default VoltageChart;