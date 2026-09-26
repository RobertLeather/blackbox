FROM docker.io/kalilinux/kali-rolling

ENV DEBIAN_FRONTEND=noninteractive

RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        wget \
        curl \
        gnupg \
        ca-certificates \
        apt-transport-https \
        software-properties-common \
        sudo \
        postgresql \
        postgresql-contrib \
        ruby \
        ruby-dev \
        build-essential \
        git \
        zlib1g-dev \
        libpq-dev \
        libsqlite3-dev \
        libpcap-dev \
        libssl-dev \
        libffi-dev \
        libxml2-dev \
        libxslt1-dev \
        libreadline-dev \
        gpg \
        unzip \
        libyaml-dev \
        bison \
        flex \
        pkg-config \
        locales \
        tzdata \
        openssh-server \
    && rm -rf /var/lib/apt/lists/*

RUN sed -i 's/#PermitRootLogin prohibit-password/PermitRootLogin yes/' /etc/ssh/sshd_config \
    && sed -i 's/#PasswordAuthentication yes/PasswordAuthentication yes/' /etc/ssh/sshd_config

RUN if ! command -v msfconsole >/dev/null 2>&1; then \
        curl -fsSL https://raw.githubusercontent.com/rapid7/metasploit-framework/master/.github/scripts/install.sh -o /tmp/metasploit-install.sh \
        && chmod +x /tmp/metasploit-install.sh \
        && /tmp/metasploit-install.sh; \
    fi

RUN service postgresql start \
    && su postgres -c "psql -tc \"SELECT 1 FROM pg_roles WHERE rolname='msf'\" | grep -q 1 || createuser -s msf" \
    && su postgres -c "psql -tc \"SELECT 1 FROM pg_database WHERE datname='msf'\" | grep -q 1 || createdb -O msf msf" \
    && su postgres -c "psql -tc \"SELECT 1 FROM pg_database WHERE datname='msf_test'\" | grep -q 1 || createdb -O msf msf_test" \
    && cp /etc/postgresql/*/main/pg_hba.conf /etc/postgresql/*/main/pg_hba.conf.bak \
    && echo "local all postgres trust" > /etc/postgresql/*/main/pg_hba.conf \
    && echo "local all all trust" >> /etc/postgresql/*/main/pg_hba.conf \
    && echo "host all all 127.0.0.1/32 trust" >> /etc/postgresql/*/main/pg_hba.conf \
    && echo "host all all ::1/128 trust" >> /etc/postgresql/*/main/pg_hba.conf \
    && service postgresql restart

RUN useradd -m kaliuser \
    && echo "kaliuser:password" | chpasswd

WORKDIR /opt/metasploit-framework

CMD ["/bin/bash", "-c", "service postgresql start >/dev/null 2>&1 || true; if command -v msfdb >/dev/null 2>&1; then msfdb reinit >/tmp/msfdb.log 2>&1 || true; fi; service ssh restart && exec bash"]

