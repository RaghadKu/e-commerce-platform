import { check } from "k6";
import http from "k6/http";

export const options = {
  vus: 50,
  iterations: 500,

  thresholds: {
    http_req_duration: ["p(50)<200", "p(95)<500", "p(99)<800"],
    http_req_failed: ["rate<0.01"],
  },
};

const BASE_URL = __ENV.BASE_URL || "http://localhost:8080";

export default function () {
  const res = http.get(`${BASE_URL}/api/products?Page=1&PageSize=20`);

  check(res, {
    "status is 200": (r) => r.status === 200,
    "has items array": (r) => Array.isArray(r.json("items")),
  });
}
