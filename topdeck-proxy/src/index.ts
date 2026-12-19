export interface Env {
	TOPDECK_API_KEY: string;
}

const ALLOWED_ORIGINS = new Set<string>([
	"https://papajohns37.github.io",
	// Temporarily add your local dev origin while testing, e.g.:
	// "https://localhost:7001",
]);

function corsHeaders(origin: string | null): Headers {
	const headers = new Headers({
		"Access-Control-Allow-Methods": "GET, POST, OPTIONS",
		"Access-Control-Allow-Headers": "Content-Type",
		"Vary": "Origin",
	});

	if (origin && ALLOWED_ORIGINS.has(origin)) {
		headers.set("Access-Control-Allow-Origin", origin);
	}

	return headers;
}

export default {
	async fetch(request: Request, env: Env): Promise<Response> {
		const origin = request.headers.get("Origin");
		const url = new URL(request.url);

		if (request.method === "OPTIONS") {
			return new Response(null, {
				status: 204,
				headers: corsHeaders(origin),
			});
		}

		if (!origin || !ALLOWED_ORIGINS.has(origin)) {
			return new Response("Forbidden", { status: 403 });
		}

		const tidMatch = url.pathname.match(/^\/tournaments\/([A-Za-z0-9_-]+)$/);
		let upstreamUrl: string;

		const headers = new Headers({
			"Authorization": env.TOPDECK_API_KEY,
			"Content-Type": "application/json",
		});

		const init: RequestInit = {
			method: request.method,
			headers,
		};

		if (request.method === "GET" && tidMatch) {
			const query = new URLSearchParams();
			const view = url.searchParams.get("view");
			if (view === "staff") {
				query.set("view", "staff");
			}
			const qs = query.toString();
			upstreamUrl = `https://topdeck.gg/api/v2/tournaments/${tidMatch[1]}${qs ? `?${qs}` : ""}`;
		} else if (request.method === "POST" && url.pathname === "/tournaments") {
			upstreamUrl = "https://topdeck.gg/api/v2/tournaments";
			init.body = await request.text();
		} else {
			return new Response("Not found", {
				status: 404,
				headers: corsHeaders(origin),
			});
		}

		const upstream = await fetch(upstreamUrl, init);
		const responseHeaders = corsHeaders(origin);
		responseHeaders.set(
			"Content-Type",
			upstream.headers.get("Content-Type") ?? "application/json"
		);

		console.log("Upstream URL:", upstreamUrl);
		console.log("Upstream status:", upstream.status);
		const rawBody = await upstream.clone().text();
		console.log("Upstream status:", upstream.status, "body:", rawBody);

		return new Response(upstream.body, {
			status: upstream.status,
			headers: responseHeaders,
		});
	},
};
