export interface Env {
	TOPDECK_API_KEY: string;
}

const ALLOWED_ORIGINS = new Set<string>([
	"https://papajohns37.github.io",
	//"https://localhost:7086",
]);

function getEffectiveOrigin(request: Request): string | null {
	const origin = request.headers.get("Origin");
	if (origin) return origin;

	const referer = request.headers.get("Referer");
	if (!referer) return null;

	try {
		return new URL(referer).origin;
	} catch {
		return null;
	}
}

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
		const effectiveOrigin = getEffectiveOrigin(request);
		const url = new URL(request.url);

		if (request.method === "OPTIONS") {
			return new Response(null, {
				status: 204,
				headers: corsHeaders(effectiveOrigin),
			});
		}

		if (!effectiveOrigin || !ALLOWED_ORIGINS.has(effectiveOrigin)) {
			return new Response("Forbidden", {
				status: 403,
				headers: corsHeaders(effectiveOrigin),
			});
		}

		const tidMatch = url.pathname.match(/^\/tournaments\/([A-Za-z0-9_-]+)$/);
		let upstreamUrl: string;

		const headers = new Headers({
			"Authorization": env.TOPDECK_API_KEY,
			"Accept": "application/json",
		});

		const init: RequestInit = {
			method: request.method,
			headers,
		};

		if (request.method === "GET" && tidMatch) {
			const query = new URLSearchParams();
			if (url.searchParams.get("view") === "staff") {
				query.set("view", "staff");
			}
			const qs = query.toString();
			upstreamUrl = `https://topdeck.gg/api/v2/tournaments/${tidMatch[1]}${qs ? `?${qs}` : ""}`;
		} else if (request.method === "POST" && url.pathname === "/tournaments") {
			upstreamUrl = "https://topdeck.gg/api/v2/tournaments";
			headers.set("Content-Type", "application/json");
			init.body = await request.text();
		} else if (tidMatch || url.pathname === "/tournaments") {
			return new Response("Method not allowed", {
				status: 405,
				headers: corsHeaders(effectiveOrigin),
			});
		} else {
			return new Response("Not found", {
				status: 404,
				headers: corsHeaders(effectiveOrigin),
			});
		}

		const upstream = await fetch(upstreamUrl, init);
		const responseHeaders = corsHeaders(effectiveOrigin);
		responseHeaders.set(
			"Content-Type",
			upstream.headers.get("Content-Type") ?? "application/json"
		);

		if (!upstream.ok) {
			const errBody = await upstream.clone().text();
			console.warn("Upstream error:", upstreamUrl, upstream.status, errBody);
		}

		return new Response(upstream.body, {
			status: upstream.status,
			headers: responseHeaders,
		});
	},
};
