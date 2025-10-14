import { useEffect, useState } from 'react';
import Container from 'react-bootstrap/Container';
import Row from 'react-bootstrap/Row';
import Col from 'react-bootstrap/Col';
import Form from 'react-bootstrap/Form';
import SpeedChart from './components/SpeedChart';
import { useTimeZone } from './contexts/TimeZoneContext';
import './App.css';

function App() {
    const { timeZone } = useTimeZone();
    const [imeis, setImeis] = useState([]);
    const [selectedImei, setSelectedImei] = useState('');
    const [loading, setLoading] = useState(true);
    const [speedData, setSpeedData] = useState([]);
    const [loadingTelemetry, setLoadingTelemetry] = useState(false);

    useEffect(() => {
        const fetchImeis = async () => {
            try {
                const response = await fetch('/api/imeis');
                if (!response.ok) {
                    throw new Error('Failed to fetch IMEIs');
                }
                const data = await response.json();
                setImeis(data);
                setLoading(false);
            } catch (error) {
                console.error('Error fetching IMEIs:', error);
                setLoading(false);
            }
        };

        fetchImeis();
    }, []);

    useEffect(() => {
        if (!selectedImei) {
            setSpeedData([]);
            return;
        }

        const fetchTelemetry = async () => {
            setLoadingTelemetry(true);
            try {
                const response = await fetch(`/api/telemetry?imei=${selectedImei}`);
                if (!response.ok) {
                    throw new Error('Failed to fetch telemetry');
                }
                const data = await response.json();
                setSpeedData(data.series.speed);
            } catch (error) {
                console.error('Error fetching telemetry:', error);
                setSpeedData([]);
            } finally {
                setLoadingTelemetry(false);
            }
        };

        fetchTelemetry();
    }, [selectedImei]);

    return (
        <Container>
            <Row className="mt-2">
                <Col xs="6"><h1>Monitor</h1></Col>
                <Col xs="6" style={{ textAlign: 'right', display: 'flex', alignItems: 'center', justifyContent: 'flex-end' }}>
                    <div aria-live="polite" style={{ fontSize: '0.95rem' }}>
                        <span style={{ color: '#6c757d', marginRight: 6 }}>Часовой пояс:</span>
                        <strong>{timeZone || '—'}</strong>
                    </div>
                </Col>
            </Row>
            <hr />
            <Row>
                <Col xs="4">
                    <Form.Select
                        aria-label="Выберите IMEI"
                        value={selectedImei}
                        onChange={(e) => setSelectedImei(e.target.value)}
                        disabled={loading}
                    >
                        <option value="">
                            {loading ? 'Загрузка...' : 'Выберите IMEI'}
                        </option>
                        {imeis.map((imei) => (
                            <option key={imei} value={imei}>
                                {imei}
                            </option>
                        ))}
                    </Form.Select>
                </Col>
            </Row>
            {selectedImei && (
                <>
                    <hr />
                    <Row>
                        <Col xs="12">
                            <h3>График скорости</h3>
                            {loadingTelemetry ? (
                                <div style={{ textAlign: 'center', padding: '20px' }}>
                                    Загрузка данных...
                                </div>
                            ) : (
                                <SpeedChart data={speedData} />
                            )}
                        </Col>
                    </Row>
                </>
            )}
        </Container>
    );
}

export default App;