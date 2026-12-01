import { check, sleep } from "k6";
import http from "k6/http";

export const options = {
  stages: [
    { duration: "30s", target: 30 }, // Ramp up to 20 concurrent users over 30s
    { duration: "30s", target: 100 }, // Stay at 20 concurrent users for 1 min
    { duration: "10s", target: 0 }, // Ramp down to 0 users
  ],
  thresholds: {
    http_req_duration: ["p(95)<500", "p(50)<200", "p(99)<800"],
    http_req_failed: ["rate<0.01"],
  },
};

const BASE_URL = __ENV.BASE_URL || "http://localhost:8080";

// Define a pool of different product UUIDs to pick from
// (Make sure these products exist in your test database)

const PRODUCTS = [
    "BE25FE6F-6D7C-47A9-A0D3-0E8DFDA29D68",
    "88626909-7BDE-457E-B35C-1EE4AB0E1807",
    "11616CDC-F24F-4BDD-83D3-1F7C6BC5E8E4",
    "46E6552D-D496-4BB9-BC0E-21D8F0AD0D8C",
    "287CCD5D-D243-4B8A-957A-25673A638E80",
    "9C68A031-1DB2-4E19-A8E1-3124A960332A",
    "922E2199-A9CE-48D6-B085-37FF29DDB38F",
    "094FC2B3-C699-423A-BCC5-383E443F97B0",
    "C9788FD2-2FA3-44F5-BA84-3CA5EEEF61D8",
    "9E44883D-5F69-4A11-91CA-3FA8E7C42EF8",
    "7A61E77F-135A-4444-8400-4DB3D5546C0D",
    "EA8FB56E-6EC9-44D5-8278-75862CC4D868",
    "EB82152B-9E83-4722-A394-902FCA0E4422",
    "5A49051B-FD5C-4040-94A0-9FD668F80C95",
    "8D037F2F-C1A8-4583-AD0C-B4D8AE9CE59D",
    "D2639D51-B01C-456B-B2A4-E2172D4AEEE4",
    "A38CB4C1-19D2-447B-93D0-F23E8420D014",
    "68B06CD1-067A-4C2D-9413-FA240872ECD6",
    "4F5D7EF2-2ACD-4478-ABD8-FD27342B94FE",
    "BD7C21FF-B104-4C01-8429-FE555671D3D7",
    "B4B2DD32-CF64-4CB2-A2F6-1D611DED5D86",
    "4DC44CD3-A86C-409F-58E9-08DF35325A7B",
    "63BB467C-40D2-4DA6-8DF1-2D3A74DCA0B4",
    "03C968AC-A1A7-431E-A7C1-315DD02D80B9",
    "90D064B4-BF4B-4E97-B882-3A3014474FE2",
    "5F7E3FF4-91CD-4258-8A8C-511FFC876E3B",
    "BD6830A8-8276-4CF2-8C9D-56F3971E0A5F",
    "B1B4074A-6FB7-4D16-9195-5D34899B8A3D",
    "8B2C6193-0FB0-4AED-BFDC-7138A25D5645",
    "C3EA317F-AC02-4FB3-8D49-769411A235AE",
    "B1A4DBEB-DFF2-463A-8EEA-78356C6ADA3B",
    "5291D3ED-5FA5-4E5E-9A8E-85A617E52F3E",
    "E1BF1229-564A-4E14-8865-7DE290018FC9",
    "B522D332-ABE8-48A3-8B54-963D0A070E4A",
    "9292865E-BDF4-4FE1-B4E8-AF2894D81E0A",
    "7EDA9CC6-2952-4A05-90A0-97BBDABCA42F",
    "C41085EF-B953-4256-AD9A-B39B8FA7683F",
    "C1F51472-2D81-4FA2-8817-C521B2EADE55",
    "F5A1E461-5DE5-402A-923C-D24DDF482337",
    "D8E50601-4A74-4CCF-8A0E-DFAD1D53A1D2",
    "5FC97071-6940-4889-86C5-ECCF312DB637",
];


// Helper function to get a random product from the array
function getRandomProduct() {
  const randomIndex = Math.floor(Math.random() * PRODUCTS.length);
  return PRODUCTS[randomIndex];
}

export default function () {
  const uniqueId = `${__VU}_${__ITER}_${Date.now()}`;
  const email = `user_${uniqueId}@test.com`;
  const password = "Password123!";
  const fullName = `Test User ${uniqueId}`;

  const baseHeaders = {
    "Content-Type": "application/json",
  };

  // ==========================================
  // 1. REGISTER USER (/api/auth/register)
  // ==========================================
  const registerPayload = JSON.stringify({
    fullName: fullName,
    email: email,
    password: password,
  });

  let res = http.post(`${BASE_URL}/api/auth/register`, registerPayload, {
    headers: baseHeaders,
  });

  if (!check(res, { "register status is 201": (r) => r.status === 201 })) {
    return;
  }

  // ==========================================
  // 2. LOGIN & GET TOKEN (/api/auth/login)
  // ==========================================
  const loginPayload = JSON.stringify({
    email: email,
    password: password,
  });

  res = http.post(`${BASE_URL}/api/auth/login`, loginPayload, {
    headers: baseHeaders,
  });

  const loginCheck = check(res, {
    "login status is 200": (r) => r.status === 200,
    "has access token": (r) => r.json("accessToken") !== undefined,
  });

  if (!loginCheck) {
    return;
  }

  const token = res.json("accessToken");
  const authHeaders = {
    "Content-Type": "application/json",
    Authorization: `Bearer ${token}`,
  };

  // ==========================================
  // 3. ADD A RANDOM ITEM TO ORDER (/api/orders/items)
  // ==========================================
  const selectedProductId = getRandomProduct();
  const randomQty = Math.floor(Math.random() * 3) + 1; // Random quantity between 1 and 3

  const addItemPayload = JSON.stringify({
    productId: selectedProductId,
    qty: randomQty,
  });

  res = http.post(`${BASE_URL}/api/orders/items`, addItemPayload, {
    headers: authHeaders,
  });

  if (!check(res, { "add item status is 201": (r) => r.status === 201 })) {
    return;
  }

  // ==========================================
  // 4. CHECKOUT ORDER (/api/orders/checkout)
  // ==========================================
  res = http.post(`${BASE_URL}/api/orders/checkout`, null, {
    headers: authHeaders,
  });

  check(res, {
    "checkout status is 200": (r) => r.status === 200,
  });

  sleep(1);
}
