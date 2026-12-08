import http from 'k6/http';
import { check, group, sleep } from 'k6';

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';
const LOGIN_EMAIL = __ENV.LOGIN_EMAIL || 'customer1@example.com';
const LOGIN_PASSWORD = __ENV.LOGIN_PASSWORD || 'Customer@12345';

const HOSTS = (__ENV.HOSTS || `${BASE_URL},${BASE_URL},${BASE_URL}`)
    .split(',')
    .map((h) => h.trim().replace(/\/+$/, ''))
    .filter(Boolean);

export const options = {
    vus: 1,
    iterations: 1,
};

function getInstanceLabel(res, fallbackHost) {
    return (
        res.headers['X-Instance-Id'] ||
        res.headers['X-Host-Name'] ||
        res.headers['X-Backend-Host'] ||
        res.headers['Server'] ||
        fallbackHost
    );
}

function callMeAcrossHosts(token, phaseTag) {
    for (const host of HOSTS) {
        for (let i = 1; i <= 3; i++) {
            const res = http.get(`${host}/api/users/me`, {
                headers: {
                    Authorization: `Bearer ${token}`,
                    Accept: 'application/json',
                },
                tags: {
                    host,
                    phase: phaseTag,
                    attempt: String(i),
                },
            });

            const backendInstance = getInstanceLabel(res, host);
            console.log(
                `[${phaseTag}] target=${host} instance=${backendInstance} attempt=${i}/3 status=${res.status}`
            );

            if (phaseTag === 'before_logout') {
                check(res, {
                    [`[${phaseTag}] ${host} #${i} is 200`]: (r) => r.status === 200,
                });
            } else {
                check(res, {
                    [`[${phaseTag}] ${host} #${i} is 401 (revoked)`]: (r) => r.status === 401,
                });
            }
        }
    }
}

export default function () {
    let token = '';

    group('1. Login once', () => {
        const loginRes = http.post(
            `${BASE_URL}/api/auth/login`,
            JSON.stringify({
                email: LOGIN_EMAIL,
                password: LOGIN_PASSWORD,
            }),
            {
                headers: {
                    'Content-Type': 'application/json',
                    Accept: 'application/json',
                },
                tags: { phase: 'login' },
            }
        );

        console.log(
            `[login] target=${BASE_URL} instance=${getInstanceLabel(loginRes, BASE_URL)} status=${loginRes.status}`
        );

        const ok = check(loginRes, {
            'login status is 200': (r) => r.status === 200,
            'access token returned': (r) => Boolean(r.json('token') || r.json('accessToken')),
        });

        if (!ok) {
            throw new Error(`Login failed (${loginRes.status}): ${loginRes.body}`);
        }

        token = loginRes.json('token') || loginRes.json('accessToken');
    });

    group('2. /api/users/me x3 on each of the 3 hosts (before logout)', () => {
        callMeAcrossHosts(token, 'before_logout');
    });

    sleep(0.5);

    group('3. Logout once', () => {
        const logoutRes = http.post(`${BASE_URL}/api/auth/logout`, null, {
            headers: {
                Authorization: `Bearer ${token}`,
            },
            tags: { phase: 'logout' },
        });

        console.log(
            `[logout] target=${BASE_URL} instance=${getInstanceLabel(logoutRes, BASE_URL)} status=${logoutRes.status}`
        );

        check(logoutRes, {
            'logout status is 204 or 200': (r) => r.status === 204 || r.status === 200,
        });
    });

    sleep(0.5);

    group('4. /api/users/me x3 on each of the 3 hosts (after logout)', () => {
        callMeAcrossHosts(token, 'after_logout');
    });
}